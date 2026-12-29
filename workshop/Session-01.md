# How Galago Sees

**Galago Workshop · Technical Session**

Hossein Nazari

![Galago workshop cover: a visibility graph with illuminated routes around opaque geometry](slides-assets/galago-cover.svg)

---

## What can we build in three sessions?

| Session | Technical question | What we will make or check |
| --- | --- | --- |
| **1 · Visibility geometry** | Can a computer tell what the eye sees? | A first-hit query you can verify by hand |
| **2 · From geometry to software** | How does that query become a Grasshopper plugin? | One observer-to-result definition and a tour of the C# behind it |
| **3 · Accuracy and scale** | How sure are we, and what happens with more observers? | A refinement comparison and a small visibility graph |

**Each two-hour session** · 15 min theory with Sara, 25 min technical concepts, 30 min live demo, 30 min practice, 10 min break, and 10 min debrief.

---

## How does seeing happen?

**Session 1 · Visibility geometry**

**What has to reach the eye for an object to be seen?**

Light from the object reaches an observer’s eye. An opaque object along that path can block it.

---

## How can a computer simulate seeing?

Represent the scene with three things.

| In the model | What we ask |
| --- | --- |
| **Observer** | Where is the eye, and which way is it looking? |
| **Object** | What geometry can be seen or block the view? |
| **Ray** | What does the eye encounter in a given direction? |

Galago traces rays from the virtual eye into the scene.

---

## What does the computer need to know about the observer?

![Observer diagram: a base point and eye height locate the eye, and a field of view gives its heading, opening angle and depth](slides-assets/galago-observer.svg)

**Eye position** sets the ray origin. The **field of view** supplies a heading, angular coverage, and a depth limit.

---

## What makes an object visible or blocking?

- A **target** is the object or point we want to check.
- An **obstacle** is geometry that can interrupt the line to it.
- In Galago, a **Brep** or **mesh** gives the solver geometry to intersect.

**Predict** — What happens if an opaque wall is behind the target?

---

## What exactly is a ray?

`P(t) = O + t · D`, with `t ≥ 0`

- **O** is the origin at the eye.
- **D** is a unit vector pointing into the scene.
- **t** is the distance from the eye. Galago checks up to **View Depth**.

**Predict** — What changes if we keep the eye fixed and rotate the direction?

---

## Are we casting a ray or tracing light?

| Visibility in Galago | Ray tracing in rendering |
| --- | --- |
| Cast a ray from the eye to find the first blocking intersection. | Often start with rays from the camera, then follow additional paths for effects such as reflection or refraction. |
| Ask whether there is a direct line of sight. | Ask what light reaches the camera and contributes to an image. |

**Predict** — What happens if the first object is a mirror? Which question would each model answer?

---

## Can a ray tell the front of a surface from the back?

![Surface sidedness diagram: the ray meets the near face against its outward normal and the far face along its outward normal](slides-assets/galago-surface-sidedness.svg)

With **N** as the surface normal and **D** as the ray direction, **N · D < 0** is front-facing and **N · D > 0** is back-facing. Near zero means the ray is nearly parallel to the surface.

---

## What changes if we flip a face normal?

Keep the same plane and the same ray. Reverse the normal from **N** to **−N**.

- The intersection point stays in the same place.
- The dot product changes sign, so the front/back classification switches.
- Near **N · D = 0**, the ray is nearly parallel. Use a numeric threshold to handle the borderline case.

The normal test describes orientation. Galago’s nearest-blocker test compares hit distances.

---

## If a ray meets several surfaces, which one blocks the view?

![First-hit diagram: an eye casts a ray toward a target and hits the nearer opaque obstacle first](slides-assets/galago-first-hit.svg)

For opaque obstacles, take the nearest valid blocking intersection. A target past that hit is occluded.

---

## Can you verify the first hit by hand?

Place the eye at `(0, 0, 0)` and look along `(1, 0, 0)`.

- Intersect two opaque faces at `x = 3` and `x = 6`. Put the target at `x = 8`.
- Predict the first hit. Move the target to `x = 2` and predict again.
- Flip the near face normal. Track the **hit point**, **distance**, **front/back label**, and **target visibility**.

Rebuild it in Rhino. Set **View Depth** past both faces, run **Line of Sight**, and compare its hit distance with each target distance.

---

## When does an intersection test need more geometry?

- An infinite plane can intersect a ray outside the edges of a modelled face.
- A bounded face adds a containment check. A mesh supports a ray test against its faces.
- Galago uses RhinoCommon intersection methods for **Brep** and **mesh** obstacles.

**Quick check** · Slide the test ray just past the edge of the face. The plane still meets it. Does the bounded face?
