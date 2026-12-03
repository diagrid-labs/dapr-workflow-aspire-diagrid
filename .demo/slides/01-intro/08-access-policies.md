---
theme: default
layout: default
---

# Who is allowed to start it

A durable process often crosses team boundaries. That makes it an API worth
protecting.

- Which apps may start this workflow
- Which may raise events into a run that is already waiting
- Which may read a run's history

Policy at the platform, not an `if` statement in every handler.
