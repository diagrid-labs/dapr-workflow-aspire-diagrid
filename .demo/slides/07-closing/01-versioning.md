---
theme: default
layout: default
---

# Workflow versioning

A workflow is not a stateless service. A run that started last week replays
against the code you deployed this morning.

*Today: V1 running against its own history*

```mermaid
%%{init: {'theme':'dark'}}%%
flowchart LR
    ENG(engineering<br/>V1) <--> ENGINE(Workflow engine)
    ENGINE <--> STATE[(Run history<br/>V1)]

    classDef default stroke:#41bd9b,stroke-width:1px
    linkStyle default stroke:#41bd9b,stroke-width:1px
```

*After deploying V2, with runs still in flight*

```mermaid
%%{init: {'theme':'dark'}}%%
flowchart LR
    ENG(engineering<br/>V2) <--> ENGINE(Workflow engine)
    ENGINE <--> STATE[(Run history<br/>V1)]

    classDef default stroke:#41bd9b,stroke-width:1px
    linkStyle default stroke:#dc3545,stroke-width:1px
```

Reorder the activities and the replay no longer matches what was recorded.

So version the workflow rather than editing it: run V1 and V2 side by side,
and let the runs that started on V1 finish on V1.
