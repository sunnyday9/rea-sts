# Issue tracker: Local Markdown

Issues and specs live under `.scratch/<feature-slug>/`.

- Spec: `spec.md`.
- Tickets: `issues/<NN>-<slug>.md`, numbered from 01, one file per ticket.
- Record triage state in a `Status:` line using `triage-labels.md`.
- Append discussion under `## Comments`.
- Completed tickets retain their triage status and add `Resolution: completed`;
  exclude them when selecting outstanding work.

When a skill says to publish work, create the corresponding local files.
When fetching a ticket, read its referenced path.

For wayfinding, use `map.md` plus numbered child tickets. Record ticket
type in `Type:`, dependencies in `Blocked by:`, and progress as
`Status: claimed` or `Status: resolved`. Claim before starting work.
Resolve by appending an `## Answer` and linking its conclusion from
the map's Decisions-so-far section. Select the lowest-numbered open,
unblocked, unclaimed ticket next.
