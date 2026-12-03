---
theme: default
layout: default
---

# Chaining

A workflow calls its activities one after the other. Each call returns a result, and
the result feeds the next call. The engine records every one, so the sequence is
replayable rather than remembered.

**Use it when** the steps have an order and each one needs the one before it.
