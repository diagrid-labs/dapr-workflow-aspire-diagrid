---
theme: default
layout: default
---

# How it works

```mermaid
%%{init: {'theme':'dark'}}%%
flowchart LR
    subgraph DET[deterministic]
      APP(Your app<br/>workflow code)
    end
    subgraph NONDET[non-deterministic]
      ACT(Activities)
      SVC(Other services)
      DB[(Databases)]
    end
    APP <--> ENGINE(Workflow engine)
    ENGINE <--> STATE[(Workflow state)]
    ENGINE --> ACT
    ACT --> SVC
    ACT --> DB

    classDef default stroke:#41bd9b,stroke-width:2px
    linkStyle default stroke:#41bd9b,stroke-width:1px
```

The workflow calls activities. The engine records every call and every result.
Replay the recording and the workflow arrives back where it was, on any machine.

That is why the split matters: the same history has to produce the same decisions.
Clocks, network calls and queries live on the right.
