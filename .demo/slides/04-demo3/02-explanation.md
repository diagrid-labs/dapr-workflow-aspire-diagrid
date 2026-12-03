---
theme: default
layout: default
---

# Human in the loop

A workflow can stop and wait for an event from outside itself, with a durable timer
that limits how long it waits. While it waits it holds no thread and no connection:
the run is a record, not a process.

**Use it when** a process needs a decision from a person, or from a system that
answers in its own time. Waiting two minutes and waiting two weeks cost the same.
