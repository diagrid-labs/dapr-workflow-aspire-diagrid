---
theme: default
layout: default
---

# Durable execution

If the process that runs your code crashes, another process will start and pickup where the previous was left.

```mermaid
%%{init: {'theme':'dark'}}%%
flowchart LR
    A1(A) --> B1(B) --> C1(C)
    A2(A) --> B2(B) --> C2(C)

    style A1 stroke:#41bd9b,stroke-width:2px
    style B1 stroke:#dc3545,stroke-width:2px
    style C1 stroke:#6c757d,stroke-width:2px,stroke-dasharray:5 5
    style A2 stroke:#41bd9b,stroke-width:2px,stroke-dasharray:5 5
    style B2 stroke:#41bd9b,stroke-width:2px
    style C2 stroke:#41bd9b,stroke-width:2px

    linkStyle 0 stroke:#41bd9b,stroke-width:1px
    linkStyle 1 stroke:#6c757d,stroke-width:1px
    linkStyle 2 stroke:#6c757d,stroke-width:1px
    linkStyle 3 stroke:#41bd9b,stroke-width:1px
```

- Each completed step is recorded, so a restart resumes rather than repeats
- Waiting costs nothing: no thread, no connection, no polling loop
- Retries, timeouts and compensation are written in the process, not around it
