---
theme: default
layout: default
---

# Fan-out and fan-in

`PreJumpChecksWorkflow` starts four subsystem checks at once, waits for all of them,
then hands the reports to one summary activity. Because the workflow starts every
activity before it awaits any of them, they run in parallel, and the run takes as
long as the slowest check.

**Reach for it when** the steps do not depend on each other and you are waiting on
all of them. About 7 seconds here, against 16 one after the other.
