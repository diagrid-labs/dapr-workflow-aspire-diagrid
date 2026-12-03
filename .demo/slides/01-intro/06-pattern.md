---
theme: default
layout: default
---

# How it works

```mermaid
%%{init: {'theme':'dark'}}%%
flowchart LR
    subgraph APPBOX[Your app]
      direction TB
      APP(Workflow code)
      subgraph NONDET[non-deterministic]
        ACT(Activities)
      end
    end
    APP <--> ENGINE(Workflow engine)
    ENGINE <--> STATE[(Workflow state)]
    ENGINE --> ACT
    ACT --> SVC(Other services)
    ACT --> DB[(Databases)]

    classDef default stroke:#41bd9b,stroke-width:2px
    linkStyle default stroke:#41bd9b,stroke-width:1px
```

The workflow calls activities. The engine records every call and every result.
Replay the recording and the workflow arrives back where it was, on any machine.

That is why only the activities are framed: the workflow has to reach the same
decisions from the same history. Clocks, network calls and queries go below the line.
