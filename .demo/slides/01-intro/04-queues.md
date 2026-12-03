---
theme: default
layout: default
---

# Queues deliver. They do not remember.

- A queue tells you a message arrived. It does not tell you where the process was.

- So the position ends up in the services: a status column, a retry counter, a compensating handler for every failure you thought of.

- You're adding a lot of non-functional overhead to ensure a safely working business process