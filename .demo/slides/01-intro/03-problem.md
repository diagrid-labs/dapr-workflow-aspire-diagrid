---
theme: default
layout: default
---

# The problem

A business process spans several services. Then one of them dies halfway.

- The work is half done, and nothing knows how far it got
- A retry runs the steps that already succeeded a second time
- The state of the process is smeared across services, logs and queues
- Someone reconstructs it by hand, from a support ticket
