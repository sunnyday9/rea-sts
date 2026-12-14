# Restore initialization semantics

ILSpy can emit an explicit C# static constructor for a type that originally had
`TypeAttributes.BeforeFieldInit`. C# then removes that metadata bit on rebuild.
This changes when the runtime must initialize the type. In this game it makes
`Darv` resolve relics while `ModelDb.Init` is still registering models.

This .NET 9 console tool uses only the BCL. It reads both assemblies without
loading or executing them, matches exact namespace/nested type names (including
generic arity), and restores **only** each matched TypeDef's `BeforeFieldInit` bit.
The original assembly is never written. Unmatched compiler-generated types are
skipped and counted; unmatched stable types prevent patching.

```powershell
dotnet run --project tools/RestoreInitializationSemantics -- original.dll rebuilt.dll --check
dotnet run --project tools/RestoreInitializationSemantics -- original.dll rebuilt.dll
```

Exit codes: 0 aligned/restored; 1 check found differing initialization bits;
2 invalid input, stable type identity mismatch, or I/O failure. The JSON audit
includes SHA-256 identities, exact target metadata tokens/file offsets, original
and restored flags, stable game type counts, unmatched type counts, and other flag
differences that this tool leaves unchanged. Redirect stdout to retain an audit.

Flag positions use the CLI metadata RVA's section mapping plus
`GetTableMetadataOffset(TypeDef)`, `GetTableRowSize(TypeDef)`, and the target row
number. Every offset is checked against the PE reader and original bytes. A patch
is verified to change exactly one bit in one byte per reported type. An exclusive
writer rechecks the complete target hash before applying changes, flushes them,
and verifies the resulting complete file hash. Signed assemblies are rejected
when a patch is required. Close consumers of the rebuilt DLL before applying.

Run this after compiling and before staging the rebuilt DLL into the runtime.
It restores the original runtime initialization contract; it does not establish
that recovered method bodies or other metadata are equivalent.
