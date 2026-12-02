---
theme: default
layout: default
---

# Chaining

`JumpWorkflow` runs four activities, one after the other. A workflow is ordinary
code that calls activities in sequence, and the result of each step is recorded.

**Reach for it when** the steps have an order and each one needs the one before it.
That recording is what makes the order survive a restart, which is demo 4.
