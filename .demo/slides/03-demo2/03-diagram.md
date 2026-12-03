---
theme: default
layout: default
---

# PreJumpChecksWorkflow

```mermaid
%%{init: {'theme':'dark'}}%%
flowchart LR
    S(Start) --> W(WarpCore)
    S --> L(LifeSupport)
    S --> H(Shields)
    S --> A(SensorArray)
    W --> SUM(SummarizeChecks)
    L --> SUM
    H --> SUM
    A --> SUM

    classDef default stroke:#41bd9b,stroke-width:1px
    linkStyle default stroke:#41bd9b,stroke-width:1px
```

All four are scheduled before any of them is awaited.
