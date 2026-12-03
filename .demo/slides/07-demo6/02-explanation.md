---
theme: default
layout: default
---

# Who is allowed to call whom

A workflow access policy is an allow-list over who may schedule which workflows and
activities. A call that matches no rule is refused. The caller is an application, not
a workflow, so the lever is which activities an application may reach.

**Use it when** a workflow crosses a team boundary and the question of who may start
or extend it stops being obvious.
