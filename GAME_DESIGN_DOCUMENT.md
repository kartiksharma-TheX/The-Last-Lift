# APEX: WORLD TOUR — Game Design Document

## 1. Vision

An original premium arcade racing title combining:

- **Cinematic arcade racing**: nitro, drifting, jumps, barrel rolls, dramatic events.
- **Car culture depth**: collection, garage, customization, meaningful upgrades.
- **World tour**: 8 visually distinct global destinations.
- **Real rivals**: 9 AI personalities with identity, skill and strategy.

Original identity only — no copied branding, maps, music, UI or code.

## 2. Core pillars

1. Spectacular high-speed arcade racing.
2. Detailed, realistic-looking supercars/hypercars.
3. Large, visually distinct environments.
4. Intelligent, competitive AI rivals.
5. Extensive collection + customization.
6. Satisfying, controllable touch driving.
7. Cinematic cameras + exceptional sound.
8. Meaningful career progression.
9. Mobile-first optimization, scalable to PC quality.

## 3. Vehicle roster (target 30–40, launch minimum 5)

Classes: Street · Tuned · Super · Hyper · Track · Concept · Electric · Classic.

Launch roster (8, all drivable, distinct handling):

| ID | Name | Class | Drivetrain | Top speed | 0–100 | Grip | Character |
|---|---|---|---|---|---|---|---|
| ST-01 | Apex Swift S | Street | FWD | 210 | 7.2s | Med | Forgiving starter |
| ST-02 | Kaze R-Tune | Tuned | RWD | 235 | 5.8s | Med+ | Lively, drift-friendly |
| SP-01 | Veltro GTS | Super | RWD | 285 | 4.1s | High | Balanced hero car |
| SP-02 | Magnate S Volt | Electric | AWD | 290 | 3.4s | High+ | Instant torque |
| HY-01 | NOIR ECLIPSE | Hyper | AWD | 340 | 2.9s | Very high | Flagship; black aero hypercar |
| TR-01 | Circuit Falke R | Track | RWD | 300 | 3.6s | Max | Downforce monster |
| CX-01 | Mirage X Concept | Concept | AWD | 330 | 3.1s | High | Nitro-efficient showpiece |
| CL-01 | Heritage GT 72 | Classic | RWD | 245 | 6.0s | Med- | Slidey, high skill reward |

**NOIR ECLIPSE** is the cover car: deep metallic black paint, aggressive aero
silhouette, wide rear tyres, sculpted fenders, carbon rear wing, diffuser,
multi-outlet exhausts, red LED tail-light signature, low ride height.
Original design inspired by that direction — not a manufacturer copy.

Per-car data: `VehicleData` ScriptableObject (stats, curves, audio profile,
camera offsets, customization slots). Catalogue: `Assets/APEX/Data/Cars/`.

## 4. Vehicle systems

- Arcade-sim hybrid physics: accel curves, speed steering, grip, suspension
  visual, weight transfer, ABS assist, handbrake, drift + counter-steer, nitro,
  air control, landing stability, collisions, surface friction, damage visuals,
  engine braking, gears/RPM sim.
- Nitro: meter, activation, recharge (drift/air/near-miss/pickup), perfect-nitro
  timing bonus, shockwave boost, flames, FOV kick, motion feel, audio pitch.
- Stunts: ramps, jumps, aerial shortcuts, barrel-roll zones, destructible props.

## 5. AI rivals (9 personalities)

Aggressive Overtaker · Defensive Racer · Precision Driver · Drift Specialist ·
Nitro Specialist · Shortcut Hunter · Consistent Professional ·
Adaptive Championship Rival · Elite Final-Boss.

Each: name, identity, car, skill, aggression, overtake style, braking profile,
nitro strategy, mistake probability, difficulty curve. Fair play: no teleports,
no impossible physics; rubber-banding strictly limited and disclosed in tuning.

## 6. World: 8 destinations

1. **Tokyo Neon District** — night neon, expressways, tunnels. (FIRST PLAYABLE)
2. **Dubai Desert Highway** — skyline, desert highway, sandstorms.
3. **Alpine Mountain Pass** — snow, hairpins, cliff roads.
4. **Miami Coastline** — coastal highway, sunset/night.
5. **London Night Circuit** — wet streets, bridges, rain.
6. **Italian Coast** — cliffs, ocean, scenic tunnels.
7. **Industrial Night Run** — freight yards, technical sections.
8. **Hyperloop Grand Circuit** — futuristic GP circuit.

Each: own geometry, materials, lighting, atmosphere, ambience, layouts.
Multiple routes/events per destination. No reskinned duplicates.

## 7. Race modes (13 — every listed mode must be implemented to be shown)

Career · Classic Circuit · Sprint · Elimination · Time Trial · Checkpoint Rush ·
Drift Challenge · Nitro Challenge · Rival Showdown · Championship Series ·
Final Boss Race · Daily Challenge · Special Event.

Rules/scoring/rewards per mode in `TECHNICAL_ARCHITECTURE.md` §Modes.

## 8. Garage & customization

3D garage, rotate/zoom/inspect, stats, comparisons.
Paint (metallic/matte), wheels + rim colour, calipers, body kits, spoilers,
decals, underglow, headlight tint.
Upgrades: Engine · Turbo · Transmission · Tyres · Suspension · Brakes · Nitro —
each with visible, measurable performance effect.

## 9. Progression & economy

Profile, XP/levels, credits, unlocks, career chapters, event rewards, rival
progression, championships, daily challenges, achievements, collection.
Balanced earn-only progression. No gambling, loot boxes, or misleading purchases.

## 10. Presentation

URP; PBR/clearcoat paint, glass, carbon, tyres, brakes, reflections,
contact shadows, headlight throw, dynamic brake lights; road detail, weather,
wet reflections, fog, particles. Quality tiers: Low / Medium / High / Ultra.
Original SFX + licensed/original music; mixer, per-car engine synth, full settings.

## 11. UI screens

Splash · Loading · Main menu · Profile · Career · World map · Event select ·
Collection · Garage · Customization · Upgrade shop · Race HUD (speed, gear,
nitro, position, lap, timer, mini-map, objectives, touch controls) · Pause ·
Results · Leaderboard · Settings · Credits. Every button must work.

## 12. Controls (Android-first)

Touch steering + buttons + optional tilt; accelerate, brake, handbrake, nitro,
camera, pause; sensitivity, layout, vibration, quality, FPS cap, audio.
Touch zones must not block the race view. Keyboard fallback in editor.

## 13. Performance targets

30 FPS baseline (low-end), 60 FPS capable devices, stable pacing, pooled spawns,
LODs, compressed textures/audio, async loads. Never claim FPS without measurement.

## 14. Definition of done (playable release)

Working menu · 1 playable track · 5+ cars · physics · nitro · touch controls ·
multiple AI · HUD · results · garage · selection · upgrades · save/load ·
audio · verified Android build. Then expand to 8 maps / 30–40 cars.
