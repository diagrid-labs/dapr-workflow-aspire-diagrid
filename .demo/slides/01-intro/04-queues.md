---
theme: default
layout: default
---

# Queues deliver. They do not remember.

A queue tells you a message arrived. It does not tell you where the process was.

So the position ends up in the services: a status column, a retry counter,
a compensating handler for every failure you thought of.

> Every service now knows about every other service's steps.
> That is a distributed monolith.
