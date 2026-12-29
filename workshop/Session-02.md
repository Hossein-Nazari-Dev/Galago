## How do many rays become a visible boundary?

**Session 2 · From geometry to software**

![Sampled boundary diagram: the same ray endpoints become a polygon when joined in angular order](slides-assets/galago-sampled-boundary.svg)

Sample the field of view, trace each ray, and connect the endpoints in angle order.

---

## How many rays do we actually cast?

A 360° turn sampled every 10° gives **36 directions**. At 2°, it gives **180**.

- Each direction needs its own intersection query.
- Endpoint order matters when we connect the boundary.
- A narrow feature can lie between samples.

**Try it** · Ask someone to predict how the same wall will look at 10° and 2° before drawing either result.

---

## Which part belongs to Grasshopper, and which part solves visibility?

![Architecture diagram: Grasshopper inputs flow through the Core solver and return as Grasshopper results](slides-assets/galago-architecture.svg)

The calculation can be tested independently of the Grasshopper canvas.

---

## How do we turn these ideas into C# types?

| C# type | What it represents |
| --- | --- |
| `PointObserver` | One observer with an ID, an eye point, and sampled viewing directions |
| `Fov2D` | Horizontal angle, heading, and view depth. `DirectionAt()` returns a direction. |
| `RayResult` | The endpoint, distance, hit status, and obstacle information for one ray |

A **class** defines the shape and behavior. An **instance** represents a particular case.

---

## How can different parts work together without knowing every detail?

- **Interface** · `IObserver` gives the solver a common way to read an eye and its view.
- **Composition** · A `PointObserver` holds a `SampledFov`, which packages a field of view with sampled directions.
- **Encapsulation** · `Fov2D` checks angle and depth when constructed and computes directions from its validated state.

---

## What does one ray return to the rest of the plugin?

`RayResult` carries the segment, endpoint, distance, and hit status. It can also carry which obstacle was hit.

**Eye and directions → Rays and hits → Boundary → Result readers**

That same result can supply traced rays for debugging and boundary geometry for display.

---

## What happens when we run a Galago component?

| Where | What happens |
| --- | --- |
| **Quick Isovist 2D** | Registers **Ray Spacing** and builds sampled viewing directions |
| **CompactSolverComponent** | Converts eye points and obstacle geometry into a scene |
| **IsovistSolver** | Traces rays, optionally refines the boundary, and returns results |

The wrapper gives the same result to readers for geometry and metrics.

---

## How does a Quick solver become a reusable Scene?

| Quick workflow | Scene workflow |
| --- | --- |
| Give the solver eye points and raw obstacle geometry. | Build observers and obstacles explicitly, then connect a **Scene**. |
| The wrapper assembles the scene from those inputs. | The same scene can feed several compatible solvers. |

Both workflows use the Core calculation.

---

## Can we trace one input all the way to an output?

1. Wire an eye, one opaque obstacle, and a Boolean **Run** into **Quick Isovist 2D**.
2. Follow **Ray Spacing** from port registration to the directions created by the sampler.
3. Inspect **Traced Rays** and **Isovist Boundaries** from **Result Geometry**.
4. Predict what happens to both outputs if the observer moves or if **Run** is turned off.
