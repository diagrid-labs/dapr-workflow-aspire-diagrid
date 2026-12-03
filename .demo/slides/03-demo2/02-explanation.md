---
theme: default
layout: default
---

# Fan-out and fan-in

A workflow can schedule several activities before it awaits any of them, then wait
for all of them at once. They run in parallel, so the run takes as long as the
slowest step rather than the sum of them.

**Use it when** the steps do not depend on each other and you need all of their
results before carrying on.
