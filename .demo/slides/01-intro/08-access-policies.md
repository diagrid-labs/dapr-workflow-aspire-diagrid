---
theme: default
layout: default
---

# Who is allowed to start it

A durable process often crosses team boundaries. That makes it an API worth
protecting.

- Which apps may start a workflow, raise events into one, or read its history
- Which apps may run an activity that lives in another app
- Named one by one, or by pattern

Policy at the platform, not an `if` statement in every handler.
