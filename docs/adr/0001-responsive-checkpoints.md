# Responsive expedition checkpoints

Capture immutable expedition snapshots on the decision thread, then write them
in order with one background writer and atomic replacement. The user chose
responsive play with visible pending/error status and completion before quitting;
a failed final checkpoint keeps the expedition open for retry. Coalesce pending
snapshots to the newest decision, never serialize mutable live state on the
writer, and retain exact run/RNG compatibility. A forced process termination
can lose an unconfirmed pending checkpoint; normal Save & Quit must await it.
