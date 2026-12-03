---
theme: default
layout: default
---

# Who is allowed to call whom

Demo 5 showed one app scheduling an activity in another. This shows somebody deciding
whether that is allowed. Same two apps, same cross-app call: one activity permitted,
one refused, by policy rather than by code.

**Reach for it when** a workflow crosses a team boundary. The caller is an app, not a
workflow, so the lever is which activities that app may reach, not which of its
workflows is asking.
