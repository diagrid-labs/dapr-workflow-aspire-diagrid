---
theme: default
layout: default
---

# Durable execution

The process is one piece of ordinary code. The platform remembers where it got to.

- Each completed step is recorded, so a restart resumes rather than repeats
- Waiting costs nothing: no thread, no connection, no polling loop
- Retries, timeouts and compensation are written in the process, not around it
- One place to read when you want to know what happened
