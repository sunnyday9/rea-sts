# Card library and campfire previews

The card library is available before starting an expedition, from the title and
pause menus, from the in-game Library button, or with L when no modal is open.
It lists all 44 catalog entries across pages, with All / Attack / Skill / Power /
Status filters. Clicking a thumbnail selects a full-size base/upgraded comparison.
Status cards show No Upgrade. Catalog browsing never changes the deck or RNG.

Campfire upgrading now has a confirmation step. Selecting an eligible deck card
opens a side-by-side comparison, including descriptions, combat-term emphasis
and printed energy costs. Choose Another Card or Escape returns to the picker.
Only Confirm Upgrade calls the expedition upgrade action and spends the rest
choice. Already upgraded and status cards cannot be selected. A stale selection
cannot upgrade a different card if the deck changes.

Printed energy costs are shared with the core rules, including Body Slam's
upgrade to zero and Corruption/Barricade's upgrade to two. Library comparisons
ignore combat-only cost modifiers. Existing save format and checkpoint behavior
are preserved. Both English and Simplified Chinese are supported.

## Verification

- 23 core checks pass against the published core.
- 16 UI/checkpoint checks pass, including full catalog pagination/filtering,
  read-only browsing, immutable comparisons, cancellation, confirmation once,
  stale-selection rejection, printed costs, and the actual form input adapters.
- 38 bilingual renderer fixtures pass, including new library, status-filter,
  camp comparison and cost-reduction views. Representative comparisons were
  visually inspected.
- Native Windows input opened the library with no expedition, changed the
  selected card, paged and filtered the catalog. It then loaded a controlled
  campfire save in an isolated copy, selected and cancelled an upgrade without
  changing the save bytes, chose Defend, confirmed its upgrade and returned to
  the path. Exactly one Defend was upgraded; the deck count and RNG were retained.

The campfire save was explicitly prepared for UI acceptance, rather than reached
by a complete playthrough. Main player saves were untouched. Exact hashes and
scope are in `evidence/card-previews-live-acceptance.json`; automated results are
in `evidence/card-previews-checks.json`. Current renderer fixtures are under
`.verification/card-previews-final/`.
