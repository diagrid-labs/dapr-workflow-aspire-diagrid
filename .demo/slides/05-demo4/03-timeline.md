---
theme: default
layout: default
---

# What the restart proves

```mermaid
%%{init: {'theme':'dark'}}%%
sequenceDiagram
    participant You
    participant App as engineering
    participant D as Diagrid

    You->>App: POST /jumps
    App->>D: PlotCourse done
    Note over App: charging the warp core
    You--xApp: stop
    Note over App,D: the app is gone, the run is not
    You->>App: start
    D->>App: resume from the last recorded step
    Note over App: charges the warp core again
    App->>D: run complete
```

**The course is plotted once. The warp core is charged twice.**

Completed work is not repeated. Work that was in flight is, which is why an activity
has to be safe to run twice.
