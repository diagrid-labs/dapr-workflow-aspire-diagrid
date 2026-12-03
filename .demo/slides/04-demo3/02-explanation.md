---
theme: default
layout: default
---

# Human in the loop

`AuthorizedJumpWorkflow` plots a course, then waits until the captain authorizes the
jump. A workflow can wait for an outside event, with a durable timer that limits how
long it waits. While it waits, it doesn't hold a thread or a connection.

**Reach for it when** a process needs a decision from a person, or from a system that
answers in its own time. Waiting two minutes and waiting two weeks cost the same.
