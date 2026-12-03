---
theme: default
layout: default
---

# Crash and recover

You start a jump, stop the app while the warp core is charging, start it again, and
the jump finishes. The workflow state lives in Diagrid, not in the app, so a dead app
does not lose the run.

**Reach for it when** the process outlives the process that started it: deployments,
restarts, scaling, a node that disappears. This is the claim the other four demos
rest on.
