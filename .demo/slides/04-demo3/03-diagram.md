---
theme: default
layout: default
---

# Demo 3: AuthorizedJumpWorkflow

```mermaid
%%{init: {'theme':'dark'}}%%
flowchart LR
    P(PlotCourse) --> R(RequestAuthorization) --> W{{Wait for the captain<br/>durable timer, 2 minutes}}
    W -->|approved| E(EngageJump)
    W -->|refused| AB(AbortJump)
    W -->|no answer in time| AB

    classDef default stroke:#41bd9b,stroke-width:1px
    linkStyle default stroke:#41bd9b,stroke-width:1px
```

Nothing is running while it waits. The run is a record, not a process.
