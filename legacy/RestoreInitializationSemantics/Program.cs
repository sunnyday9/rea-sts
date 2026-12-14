using System.Buffers.Binary;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

internal static class Program
{
    private const uint BeforeFieldInit = (uint)TypeAttributes.BeforeFieldInit;

    public static int Main(string[] args)
    {
        if (args is ["--help"])
        {
            Console.WriteLine("RestoreInitializationSemantics <original.dll> <rebuilt.dll> [--check]");
            Console.WriteLine("Writes an audit as JSON. --check performs no writes and exits 1 on mismatches; errors exit 2.");
            return 0;
        }

        try
        {
            bool check = args.Contains("--check", StringComparer.Ordinal);
            string[] paths = args.Where(argument => argument != "--check").ToArray();
            if (paths.Length != 2 || paths.Any(path => path.StartsWith("--", StringComparison.Ordinal)))
                throw new ArgumentException("Expected <original.dll> <rebuilt.dll> [--check].");

            string originalPath = Path.GetFullPath(paths[0]);
            string targetPath = Path.GetFullPath(paths[1]);
            if (!check && string.Equals(originalPath, targetPath, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("The rebuilt output must be a different file from the original.");

            byte[] originalBytes = File.ReadAllBytes(originalPath);
            byte[] targetBytes = File.ReadAllBytes(targetPath);
            AssemblyFacts original = ReadAssembly(originalBytes);
            AssemblyFacts target = ReadAssembly(targetBytes);
            if (original.AssemblyName != target.AssemblyName)
                throw new InvalidDataException("The original and rebuilt assembly names differ.");

            var originalTypes = original.Types.ToDictionary(type => type.FullName, StringComparer.Ordinal);
            var targetTypes = target.Types.ToDictionary(type => type.FullName, StringComparer.Ordinal);
            TypeFacts[] unmatchedOriginal = original.Types.Where(type => !targetTypes.ContainsKey(type.FullName)).ToArray();
            TypeFacts[] unmatchedTarget = target.Types.Where(type => !originalTypes.ContainsKey(type.FullName)).ToArray();
            var changes = new List<FlagChange>();
            var otherFlagDifferences = new List<FlagDifference>();
            int matched = 0;
            int matchedGameTypes = 0;

            foreach (TypeFacts rebuiltType in target.Types)
            {
                if (!originalTypes.TryGetValue(rebuiltType.FullName, out TypeFacts? originalType))
                    continue;

                matched++;
                if (rebuiltType.IsStableGameType)
                    matchedGameTypes++;
                uint expectedFlags = (rebuiltType.Flags & ~BeforeFieldInit) | (originalType.Flags & BeforeFieldInit);
                if (expectedFlags != rebuiltType.Flags)
                {
                    changes.Add(new FlagChange(rebuiltType.FullName, rebuiltType.Token, rebuiltType.FlagsOffset,
                        FormatFlags(originalType.Flags), FormatFlags(rebuiltType.Flags), FormatFlags(expectedFlags),
                        rebuiltType.CompilerGenerated, rebuiltType.IsStableGameType));
                }

                if ((originalType.Flags & ~BeforeFieldInit) != (rebuiltType.Flags & ~BeforeFieldInit))
                {
                    otherFlagDifferences.Add(new FlagDifference(rebuiltType.FullName,
                        FormatFlags(originalType.Flags), FormatFlags(rebuiltType.Flags), rebuiltType.IsStableGameType));
                }
            }

            string[] unmatchedStableOriginal = unmatchedOriginal.Where(type => !type.CompilerGenerated).Select(type => type.FullName).ToArray();
            string[] unmatchedStableTarget = unmatchedTarget.Where(type => !type.CompilerGenerated).Select(type => type.FullName).ToArray();
            bool stableIdentityMismatch = unmatchedStableOriginal.Length != 0 || unmatchedStableTarget.Length != 0;
            string beforeHash = Hash(targetBytes);
            string afterHash = beforeHash;
            int changedBytes = 0;

            if (!check && !stableIdentityMismatch && changes.Count != 0)
            {
                if (original.Signed || target.Signed)
                    throw new InvalidDataException("Signed assemblies cannot be patched without invalidating their signatures.");

                byte[] patched = (byte[])targetBytes.Clone();
                var allowedChangedOffsets = new HashSet<int>();
                foreach (FlagChange change in changes)
                {
                    uint expected = Convert.ToUInt32(change.RestoredFlags[2..], 16);
                    BinaryPrimitives.WriteUInt32LittleEndian(patched.AsSpan(change.FlagsOffset, sizeof(uint)), expected);
                    allowedChangedOffsets.Add(change.FlagsOffset + 2);
                }

                for (int offset = 0; offset < targetBytes.Length; offset++)
                {
                    if (targetBytes[offset] == patched[offset])
                        continue;
                    if (!allowedChangedOffsets.Contains(offset) || (targetBytes[offset] ^ patched[offset]) != 0x10)
                        throw new InvalidOperationException("The proposed patch changed bytes outside the BeforeFieldInit bits.");
                    changedBytes++;
                }
                if (changedBytes != changes.Count)
                    throw new InvalidOperationException("The proposed byte count does not match the audited type changes.");

                // Hold an exclusive writer and recheck its entire content before touching any flag.
                using var output = new FileStream(targetPath, FileMode.Open, FileAccess.ReadWrite, FileShare.Read);
                if (Convert.ToHexStringLower(SHA256.HashData(output)) != beforeHash)
                    throw new IOException("The rebuilt output changed after inspection. Nothing was patched.");
                foreach (FlagChange change in changes)
                {
                    output.Position = change.FlagsOffset;
                    output.Write(patched.AsSpan(change.FlagsOffset, sizeof(uint)));
                }
                output.Flush(flushToDisk: true);
                output.Position = 0;
                afterHash = Convert.ToHexStringLower(SHA256.HashData(output));
                if (afterHash != Hash(patched))
                    throw new IOException("The patched output did not match the audited bytes. Re-run --check before retrying.");
            }

            string status = stableIdentityMismatch ? "stable-type-identity-mismatch"
                : check && changes.Count != 0 ? "mismatch"
                : !check && changes.Count != 0 ? "restored" : "aligned";
            var audit = new
            {
                Status = status,
                CheckOnly = check,
                OriginalPath = originalPath,
                TargetPath = targetPath,
                OriginalSha256 = Hash(originalBytes),
                TargetSha256Before = beforeHash,
                TargetSha256After = afterHash,
                OriginalTypes = original.Types.Count,
                TargetTypes = target.Types.Count,
                MatchedTypes = matched,
                MatchedStableGameTypes = matchedGameTypes,
                UnmatchedCompilerGeneratedOriginalCount = unmatchedOriginal.Count(type => type.CompilerGenerated),
                UnmatchedCompilerGeneratedTargetCount = unmatchedTarget.Count(type => type.CompilerGenerated),
                UnmatchedStableOriginalTypes = unmatchedStableOriginal,
                UnmatchedStableTargetTypes = unmatchedStableTarget,
                BeforeFieldInitMismatches = changes.Count,
                StableGameTypeMismatches = changes.Count(change => change.StableGameType),
                ChangedBytes = changedBytes,
                Changes = changes,
                OtherFlagDifferences = otherFlagDifferences
            };
            Console.WriteLine(JsonSerializer.Serialize(audit, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
                WriteIndented = true
            }));
            return stableIdentityMismatch ? 2 : check && changes.Count != 0 ? 1 : 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine($"RestoreInitializationSemantics: {exception.Message}");
            return 2;
        }
    }

    private static AssemblyFacts ReadAssembly(byte[] bytes)
    {
        using var stream = new MemoryStream(bytes, writable: false);
        using var pe = new PEReader(stream);
        MetadataReader metadata = pe.GetMetadataReader();
        if (!metadata.IsAssembly)
            throw new InvalidDataException("The selected file is not a managed assembly.");
        CorHeader cor = pe.PEHeaders.CorHeader ?? throw new InvalidDataException("The selected file has no CLI header.");
        int metadataOffset = RvaToFileOffset(pe.PEHeaders, cor.MetadataDirectory.RelativeVirtualAddress);
        if (metadataOffset != pe.PEHeaders.MetadataStartOffset)
            throw new InvalidDataException("The metadata RVA and PE reader disagree about the metadata file offset.");
        int tableOffset = metadata.GetTableMetadataOffset(TableIndex.TypeDef);
        int rowSize = metadata.GetTableRowSize(TableIndex.TypeDef);
        if (rowSize < sizeof(uint))
            throw new InvalidDataException("The TypeDef table row is too small for its flags.");

        var names = new Dictionary<TypeDefinitionHandle, string>();
        string GetFullName(TypeDefinitionHandle handle)
        {
            if (names.TryGetValue(handle, out string? cached))
                return cached;
            TypeDefinition definition = metadata.GetTypeDefinition(handle);
            string name = metadata.GetString(definition.Name); // Includes generic arity.
            TypeDefinitionHandle parent = definition.GetDeclaringType();
            string space = metadata.GetString(definition.Namespace);
            string result = !parent.IsNil ? GetFullName(parent) + "+" + name
                : space.Length == 0 ? name : space + "." + name;
            names.Add(handle, result);
            return result;
        }

        bool IsGenerated(TypeDefinitionHandle handle)
        {
            TypeDefinition definition = metadata.GetTypeDefinition(handle);
            string name = metadata.GetString(definition.Name);
            if (name.Contains('<') || name.Contains("_003C", StringComparison.Ordinal))
                return true;
            foreach (CustomAttributeHandle attributeHandle in definition.GetCustomAttributes())
            {
                CustomAttribute attribute = metadata.GetCustomAttribute(attributeHandle);
                EntityHandle constructor = attribute.Constructor;
                if (constructor.Kind != HandleKind.MemberReference)
                    continue;
                EntityHandle parent = metadata.GetMemberReference((MemberReferenceHandle)constructor).Parent;
                if (parent.Kind != HandleKind.TypeReference)
                    continue;
                TypeReference attributeType = metadata.GetTypeReference((TypeReferenceHandle)parent);
                if (metadata.GetString(attributeType.Namespace) == "System.Runtime.CompilerServices"
                    && metadata.GetString(attributeType.Name) == "CompilerGeneratedAttribute")
                    return true;
            }
            TypeDefinitionHandle enclosing = definition.GetDeclaringType();
            return !enclosing.IsNil && IsGenerated(enclosing);
        }

        var types = new List<TypeFacts>();
        foreach (TypeDefinitionHandle handle in metadata.TypeDefinitions)
        {
            TypeDefinition definition = metadata.GetTypeDefinition(handle);
            if (metadata.GetString(definition.Name) == "<Module>")
                continue;
            int relativeOffset = checked(tableOffset + (MetadataTokens.GetRowNumber(handle) - 1) * rowSize);
            if (relativeOffset < 0 || relativeOffset > cor.MetadataDirectory.Size - sizeof(uint))
                throw new InvalidDataException("A TypeDef flag lies outside the CLI metadata directory.");
            int flagsOffset = checked(metadataOffset + relativeOffset);
            if (flagsOffset < 0 || flagsOffset > bytes.Length - sizeof(uint))
                throw new InvalidDataException("A TypeDef flag lies outside the file.");
            uint flags = (uint)definition.Attributes;
            if (BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(flagsOffset, sizeof(uint))) != flags)
                throw new InvalidDataException("The calculated TypeDef offset does not contain its reported flags.");
            types.Add(new TypeFacts(GetFullName(handle), $"0x{MetadataTokens.GetToken(handle):x8}",
                flagsOffset, flags, IsGenerated(handle)));
        }

        bool signed = (cor.Flags & CorFlags.StrongNameSigned) != 0
            || (pe.PEHeaders.PEHeader?.CertificateTableDirectory.Size ?? 0) != 0;
        return new AssemblyFacts(metadata.GetString(metadata.GetAssemblyDefinition().Name), types, signed);
    }

    private static int RvaToFileOffset(PEHeaders headers, int rva)
    {
        SectionHeader[] sections = headers.SectionHeaders
            .Where(section => rva >= section.VirtualAddress && (long)rva < (long)section.VirtualAddress + section.SizeOfRawData)
            .ToArray();
        if (sections.Length != 1)
            throw new InvalidDataException("The metadata RVA has no unambiguous file-backed section.");
        SectionHeader section = sections[0];
        return checked(section.PointerToRawData + rva - section.VirtualAddress);
    }

    private static string Hash(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));
    private static string FormatFlags(uint flags) => $"0x{flags:x8}";

    private sealed record AssemblyFacts(string AssemblyName, List<TypeFacts> Types, bool Signed);
    private sealed record TypeFacts(string FullName, string Token, int FlagsOffset, uint Flags, bool CompilerGenerated)
    {
        public bool IsStableGameType => !CompilerGenerated && FullName.StartsWith("MegaCrit.Sts2.", StringComparison.Ordinal);
    }
    private sealed record FlagChange(string FullName, string TargetToken, int FlagsOffset,
        string OriginalFlags, string RebuiltFlags, string RestoredFlags, bool CompilerGenerated, bool StableGameType);
    private sealed record FlagDifference(string FullName, string OriginalFlags, string RebuiltFlags, bool StableGameType);
}
