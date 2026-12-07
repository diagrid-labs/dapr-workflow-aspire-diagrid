---
theme: default
layout: default
---

# Queues deliver. They do not remember.

- A queue tells you a message arrived, not where the process was.

- So the state lands in your services: a status column, a retry counter, a handler per failure.

- It's the choreography vs orchestration problem

```mermaid
%%{init: {'theme':'dark'}}%%
flowchart LR
    subgraph WHERE["where is the process?"]
      direction LR
      A("A<br>status column") -- queue --> B("B<br>retry counter") -- queue --> C("C<br>compensation")
    end

    classDef default stroke:#41bd9b,stroke-width:1px
    style WHERE fill:none,stroke:#F0C75E,stroke-width:1px,rx:12,ry:12
    linkStyle default stroke:#41bd9b,stroke-width:1px
```
