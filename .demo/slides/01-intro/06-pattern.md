---
theme: default
layout: default
---

# How it works

```mermaid
%%{init: {'theme':'dark'}}%%
flowchart LR
    APP(Your app<br/>workflow code) <--> ENGINE(Workflow engine)
    ENGINE <--> STATE[(Workflow state)]
    ENGINE --> ACT(Activities)
    ACT --> SVC(Other services)
    ACT --> DB[(Databases)]

    classDef default stroke:#41bd9b,stroke-width:2px
    linkStyle default stroke:#41bd9b,stroke-width:1px
```

The workflow calls activities. The engine records every call and every result.
The activities are where the outside world is: your other services, your databases.

Replay the recording and the workflow arrives back where it was, on any machine.

> The workflow has to be **deterministic**: the same history must produce the same
> decisions. The activities do not. Clocks, network calls and queries belong in them.
