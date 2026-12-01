# Three-leg hub — leg 2: Python runner

One screen for all three legs. The runner reads `projects.json`,
builds each project, runs it, checks its output, and prints a
dashboard table.

## Run it

```sh
python3 hub.py                # build + run everything registered
python3 hub.py --list         # show registered projects
python3 hub.py --project NAME # only one project
python3 hub.py --no-build     # run without rebuilding
```

## v1 (2026-11-29)

All 36 runnable projects registered and passing — 36 of 36 in 1m 32s.
The first five were wired in one at a time (Call_VarsAI14, RobotEngine,
MemNonAIME, ScanLinkAI, FoxMail); then Saul said to do them all, and the
rest came in from the proven list with their own build, keys, and
expected output. The full run log is `full-run-2026-11-29.log`.

## v2 — Leg 3 arrives (2026-11-29)

The first C# program joined: **Leg3**, a starter in `leg3/Leg3/` that
prints "Leg 3 online: C# leg standing by." Full run now **37 of 37 in
1m 33s** (log: `full-run-2026-11-29-leg3.log`).

Then the first real C# program: **CallVars** (`leg3/CallVars/`), a
faithful C# mimic of the original C++ CALL-VARS — same classes
(FoxCharacter, FoxMathEngine, FoxStorage, FoxMail, VectorND,
DimensionEngine, FoxSpatialView), same menu 1-9 and 0, same FoxMath
(standard vs 2x), same inbox file (`call_vars_inbox.txt`). Verified
side by side: the C++ original and the C# port were run on the same
nine scripted inputs (shutdown, math, spatial view, move, dimensions,
talk, rotate, character info, inbox) and the outputs match line for
line, including the saved inbox file. Full run then **38 of 38 in
1m 34s** (log: `full-run-2026-11-29-callvars-cs.log`).

Second C# mimic, same day: **FoxMail** (`leg3/FoxMail/`), a faithful
C# port of the original C++ FoxMail — same dual math, same message
store, same inbox display. Output matches the C++ original exactly.
Full run then **39 of 39 in 1m 36s** (log:
`full-run-2026-11-29-foxmail-cs.log`).

Third C# mimic, same day: **OmniWeaver** (`leg3/OmniWeaver/`), a
faithful C# port of the original C++ OmniWeaver — same four subsystems
(Math, Memory, Observer, Archive), same routing, broadcast, workflow,
and command loop. Verified side by side on eleven scripted sessions
(commands, math, memory, broadcast, workflow, log): outputs match
line for line, including the log, memory, and archive files it writes.
Full run then **40 of 40 in 1m 39s** (log:
`full-run-2026-11-29-omniweaver-cs.log`).

Fourth C# mimic, same day: **AscensionEngine** (`leg3/AscensionEngine/`),
a faithful C# port of the original C++ Ascension Engine — same
character, observation/question/reflection/perspective/math engines,
memory, event logger, metrics, and menu 1-12 and 0. Verified side by
side on fifteen scripted sessions: outputs match line for line,
including the events and memory files it writes. Full run then **41 of
41 in 1m 40s** (log: `full-run-2026-11-29-ascension-cs.log`).

Fifth C# mimic, same day: **NewJerusalem** (`leg3/NewJerusalem/`), a
faithful C# port of the original C++ New Jerusalem AI — same knowledge,
inquiry, reasoning, reflection, and chronology engines, same character,
same event logger, same menu 1-11 and 0. The persistent files use the
same quoted format as the C++ (`std::quoted`), so the knowledge,
timeline, and events files are byte-identical. Verified side by side
on fourteen scripted sessions: outputs match line for line, including
all three files. Full run then **42 of 42 in 1m 40s** (log:
`full-run-2026-11-29-newjerusalem-cs.log`).

Sixth C# mimic, same day: **Equallibrim** (`leg3/Equallibrim/`), a
faithful C# port of the original C++ Equallibrim-Engine — same
RealityLayer, EquilibriumCore, EnergyStorage, SuperpositionMemory, and
StateTransitionEngine, same three reality layers and demo run. Every
number prints fixed to 4 decimals, same as the C++. Verified side by
side: output matches the original exactly. Full run then **43 of 43 in
1m 40s** (log: `full-run-2026-11-29-equallibrim-cs.log`).

Seventh C# mimic, same day: **ForceField** (`leg3/ForceField/`), a
faithful C# port of the original C++ ForceFieldAI9 v2.0 — same VecN,
Particle, ForceField, HyperSphericalField (4 falloff types),
ReflectiveField, TensorField, CoupledField, VortexField, DragField,
OscillatingField, FieldStack, and Simulation engine, same 5D demo (3
particles, 5 fields, 1000 steps). Verified side by side: output
matches the original exactly, number for number across the whole
simulation. Full run then **44 of 44 in 1m 45s** (log:
`full-run-2026-11-29-forcefield-cs.log`).

Eighth C# mimic, same day: **AIDoors** (`leg3/AIDoors/`), a faithful
C# port of the original C++ AIDoors9 — same Vector7D,
WorkStealingQueue (Chase-Lev deque), ThreadPool, Particle, PSOEngine
(Rastrigin fitness), AtomicStigmergyField, Door, and AIDoorsNexus,
same CLI (create / destroy / list / bifurcate / quit). The program is
threaded and random, so exact numbers differ run to run in both
languages; with empty stdin the output matches the C++ exactly, and a
scripted session matches in shape. Quirk found while porting: the
original's `updateGlobalBest` never writes the best position (the
check under the lock compares the new fitness against itself), so the
status line always shows Pos [0.00, 0.00...]. The C# port mirrors it
faithfully; Saul can choose to fix it in both. Full run then **45 of
45 in 1m 46s** (log: `full-run-2026-11-29-aidoors-cs.log`).

Ninth C# mimic, same day: **WebsiteEngineering**
(`leg3/WebsiteEngineering/`), a faithful C# port of the original C++
WebsiteEngineeringSite — same Core engine registry, HomeEngine,
CustomerBrief, TemplateLibrary, BriefEngine, SiteBuilderEngine,
ProgramBuilderEngine, ArchitectCharacter, ProjectMemory, EventLogger,
and CentralNode, same menu and --demo run (Rosewood Bakery). Verified
side by side on eleven scripted sessions: outputs match line for
line, including every file the programs write (HTML pages, program
scaffold, project and event logs). Full run then **46 of 46 in 1m 47s**
(log: `full-run-2026-11-29-website-cs.log`).

Tenth C# mimic, same day: **ScanLink** (`leg3/ScanLink/`), a faithful
C# port of the original C++ ScanLinkAI — same ScannerEngine,
CapabilityEngine, DiagnosticEngine, AdaptationEngine, LearningEngine,
and ScanLinkSystem, same menu (1-7, 0 exit). Verified side by side on
sixteen scripted sessions: outputs match line for line, including the
shared number-format state (a capability list shown after a
diagnostic prints "90.0%" where it printed "90%" before). Full run
now **47 of 47 in 1m 51s** (log:
`full-run-2026-11-29-scanlink-cs.log`).

Eleventh C# mimic, same day: **NsonEngine** (`leg3/NsonEngine/`), a
faithful C# port of the original C++ NsonEngine1-2-3AI — same
CodeValidator, FileMaker, TemplateLibrary, CodeGenerator, and
NsonCore, same menu (1-6, 0 exit). Verified side by side on sixteen
scripted sessions: outputs match line for line, and every file the
programs generate (C++ class, C++ project, Python script, HTML page)
matches byte for byte, including the duplicate-name and invalid-name
cases. Full run now **48 of 48 in 1m 55s** (log:
`full-run-2026-11-29-nsonengine-cs.log`).

Twelfth C# mimic, same day: **BlackLaw** (`leg3/BlackLaw/`), a
faithful C# port of the original C++ BlackLawAI — same LegalIssue,
Evidence, CaseEvent, CaseFile, and BlackLawAI9Engine, same menu (1-9,
0 exit). Verified side by side on twenty scripted sessions: outputs
match line for line, including the full case flow (create a case, add
an issue, add evidence, add a timeline event, then analyze it) and
the edge cases like an empty question or a choice with a trailing
space. Full run now **49 of 49 in 1m 56s** (log:
`full-run-2026-11-29-blacklaw-cs.log`).

Thirteenth C# mimic, same day: **RealityBridge**
(`leg3/RealityBridge/`), a faithful C# port of the original C++
RealityBridge — same Vector3, Observation, BridgeEvent,
RealityState, ValidationResult, and TheRealityBridge, with the same
straight-line demo (no menu — the original runs once and waits for
ENTER). Verified side by side three ways (no input, pressing ENTER,
extra input): outputs match with timestamps normalized, and the
numbers check out (translated 110/210/60, distance 75, confidences
95% and 85%, revision 4, validation PASSED). Full run now **50 of 50
in 1m 58s** (log: `full-run-2026-11-29-realitybridge-cs.log`).

Fourteenth C# mimic, same day: **Man** (`leg3/Man/`), a faithful
C# port of the original C++ MAN (Management Asset Network) — same
Asset, ManagementAssetNetwork, and menu (1-10, 0 exit), including
the binary database MAN_Assets.dat, byte for byte the C++ format.
Verified side by side on twenty-five scripted sessions (outputs and
database files match), plus persistence and both directions of
cross-compatibility (a database written by the C++ opens in the C#
and the other way round) and corrupt/truncated databases. Full run
now **51 of 51 in 1m 58s** (log:
`full-run-2026-11-29-man-cs.log`).

Fifteenth C# mimic, same day: **ContainmentUnit** (`leg3/ContainmentUnit/`),
a faithful C# port of the original C++ ContainmentUnit9 — same
ThreadRandom (xoshiro256**), SpectralSignature, SpectralEntity,
PhaseTrap, and AetherCore, same 50-tick, 500 ms demo with five
entities and twelve traps. The entity signatures are seeded by the
libstdc++ string hash, which the port reproduces exactly (verified
for all five ids). Quirk found: the original reads a trap value it
never sets, and in the built program that slot holds NaN on most
engages — NaN slips past the 0.3 containment check, so four entities
get contained instead of one. The C# port models that slot (0.0 on
the first engage of each tick, NaN after) so the output matches the
original byte for byte — all 420 lines, stdout and stderr. Full run
now **52 of 52 in 2m 28s** (log:
`full-run-2026-11-29-containment-cs.log`).

Sixteenth C# mimic, same day: **StarShip** (`leg3/StarShip/`), a
faithful C# port of the original C++ StarShipAI9 — the Starship
Navigation Computer v2.0, same Config constants, Logger (timestamped,
to stderr, with an audit log), exception hierarchy, StringUtils,
StarSystem, StarDatabase (47 real star systems with coordinates
relative to Sol), MathUtils (TNG warp scale), WarpDrive (TNG /
Cochrane scales), NavigationComputer (course plotting), InputHandler,
and the menu-driven system. Verified side by side on eighteen
scripted sessions — course plotting at warp 5 and 9.5, the Cochrane
scale, the full star map, searches (found, not found, partial),
the audit log, the config toggles, and every error path — outputs
and error streams match exactly, timestamps normalized. One detail
worth knowing: the C++ draws its boxes in three widths (banner 62,
menu and course boxes 60, narrow boxes 36). Full run now **53 of
53 in 2m 29s** (log: `full-run-2026-11-29-starship-cs.log`).

Seventeenth C# mimic, same day: **XrHolodeck** (`leg3/XrHolodeck/`),
a faithful C# port of the original C++ XrHolodeck — the 3D–7D
Extended Reality engine itself, same VectorND, DimensionEngine
(3–7 dimensions, plane rotation, projection to 3D), HoloObject,
HoloCamera, HoloScene (objects, save/load with quoted names),
SpatialSelector (nearest object), HoloRenderer (61x25 ASCII
screen), HoloSystem (status), and the command-driven system.
Verified side by side on twenty-four scripted sessions — dimensions,
adding, moving, rotating (down to the 6.12323e-17 wobble in
cos 90°), hiding, selecting, the camera, the renderer in 3D, 4D
and 7D, saving and loading scenes, and every error path — outputs,
error streams, and the saved scene files match exactly. The scene
files are cross-compatible both ways: the C++ loads a scene the
C# saved, and the C# loads one the C++ saved. Full run now **54 of
54 in 2m 34s** (log: `full-run-2026-11-29-xrholodeck-cs.log`).

Eighteenth C# mimic, same day: **Cloaking_CAI** (`leg3/Cloaking/`),
a faithful C# port of the original C++ Cloaking_CAI — the Cloak
Simulation Engine, same neural network (3 in, 6 hidden, 2 out,
all weights 0.5) steering the cloak field, same 16x16x16 field
raster, same phase shifter, same particle VFX, and the same
three-thread simulation: physics every 100 ms, AI every 500 ms,
raster every 200 ms, running five seconds flat. Verified side by
side on five runs each — every run byte-for-byte identical, thirty
lines, twenty-five phase ticks from Layer 1 through 6, wrapping
to 0, landing on Layer 4. Two quiet details: the particle effects
never print, because the simulation never spawns any particles,
and the AI's high-threat warning never fires — the threat never
tops 0.8. Both are ported exactly as written anyway. Full run now
**55 of 55 in 2m 39s** (log: `full-run-2026-11-29-cloaking-cs.log`).

Nineteenth C# mimic, same day: **PenAI** (`leg3/PenAI/`), a
faithful C# port of the original C++ PenAI — the Peace Emergent
Network AI, same StrategicPlanningEngine with its four mission
objectives, same ReconAgent with its findings, same
ReportingAgent writing penai_report.txt, same SafetyManager
authorizing the engagement, and the same AutonomousSystem running
them in order against example.com. Verified side by side on three
runs each — stdout, stderr, and the report file match exactly.
One detail worth knowing: the report lists its findings os, open
ports, domain — not the order they were found in. That is the
C++ unordered map's own iteration order, and the port keeps it.
Full run now **56 of 56 in 2m 41s** (log:
`full-run-2026-11-29-penai-cs.log`).

Twentieth C# mimic, same day: **GeoFenceAI** (`leg3/GeoFence/`),
a faithful C# port of the original GeoFenceAI — which is Node.js,
not C++. The shape math is the same (circle, square with the
radius as the half-side, triangle by the same-side-of-each-edge
test, all in meters with the equirectangular approximation), and
the server's rules are all there too: creating fences with the
same validation messages, checking a point against a merchant's
fences, matches sorted nearest first. The one thing that stayed
behind is the database: the original talks to Postgres and
PostGIS, so the C# keeps the fences in memory instead, and the
same rules run on top. Verified side by side against a Node
reference running the real shapes.js — the demo output matches
exactly, all twenty-one lines: a street corner in New York, 50
metres north inside the circle, 150 metres out, the square's
corner inside, the triangle's centroid inside, and checking that
point finds all three fences nearest first, the triangle at
30.94 metres, then the circle and the square at 50 each. Full
run now **57 of 57 in 2m 45s** (log:
`full-run-2026-11-29-geofence-cs.log`).

Twenty-first C# mimic, same day: **SabbathWeaverAI**
(`leg3/SabbathWeaver/`), a faithful C# port of the original
SabbathWeaverAI — the weaver of Sabbath layers across calendars
and dimensions, same 120x40 framebuffer, same VecN points in 4D–7D
spaces, same wormhole network, same calendar engine (Jewish,
Gregorian, Ethiopian, Lunar, Astrological, Universal), same moon
and solar cycles, same neural learner, and the same Memnon AI
watching for three or more Sabbath layers to converge. Verified
side by side on three frames — the output matches the C++
byte for byte, all 14,558 bytes, ANSI codes and all. The hard
part was the randomness: the C++ never seeds its random numbers,
so the port carries a bit-exact replica of the glibc random()
generator, proved first against the C library (the first ten
values and all six wormholes match exactly). Two quiet details:
the C++ compiler evaluates the wormhole coordinates right to
left, so the y value is drawn before the x, and the wormholes
are built before the dimensional spaces — both kept. Today is
Sunday the 29th, so only Lunar is lit, with its star. Full run
now **58 of 58 in 2m 51s** (log:
`full-run-2026-11-29-sabbath-cs.log`).

Twenty-second C# mimic, same day: **Oracle Out**
(`leg3/OracleOut/`), a faithful C# port of the original Oracle
Out — the Core Console Engine, same banner, same help list,
same status block, same oracle response ("The signal is
aligned. Proceed without hesitation."), and the same loop that
reads a line at a time, lowercases it, and dispatches it. HELP
and HeLp both work, and a command with spaces around it is
unknown, just like the original. Verified side by side on
eleven scripted sessions — stdout and stderr match exactly.
The one interesting bit is clear: the original shells out to
the system's clear command, so the C# does exactly the same —
same command, same result. Here, with no terminal set, that
means it prints "TERM environment variable not set." and clears
nothing, in both. Full run now **59 of 59 in 2m 43s** (log:
`full-run-2026-11-29-oracle-cs.log`).

Twenty-third C# mimic, same day: **MemNonAIME**
(`leg3/MemNon/`), the smallest mimic yet — 42 lines in the
original, a struct with an id and a value, a list of three of
them, printed, then each value raised by half and printed
again, landing on 1.6, 2.7 and 3.8. The one thing that matters
is that the values are float, not double: in float, 3.3 plus
0.5 prints as 3.8, and the C# keeps them float, so it lands
exactly where the C++ does. Verified side by side on three
runs — stdout and stderr match exactly. Full run now **60 of
60 in 2m 47s** (log: `full-run-2026-11-29-memnon-cs.log`).

Twenty-fourth C# mimic, same day: **SaulWattsTurbine**
(`leg3/SaulWatts/`), Saul's own turbine, in C# now — the
ComputeBlade that turns spin into watts, the PotionReservoir
that distills excess power into potion and pays it back as a
boost, and the ClockInverter that regulates power against
demand, run in order by a straight-line demo. The numbers land
where they should: the blade at 3600 RPM makes 24.40 watts,
and at 4600 it makes 190.55 — the blade only lets its speed
change by 1000 at a time, so asking for 5000 lands at 4600,
and the demo says so. Then the reservoir distills 2.50 units
and pays back a 2.50 boost, the blade nudges up to 190.74, and
the inverter turns 1000 watts in against 500 demand into 490.00
watts out at 3.53 GHz. Every number prints with two decimals,
the way the C++ does after fixed(2) is set once and sticks.
Verified side by side on three runs — stdout and stderr match
exactly. Full run now **61 of 61 in 2m 49s** (log:
`full-run-2026-11-29-saulwatts-cs.log`).

Twenty-fifth C# mimic, same day: **SOL-TriggerCognitionApp**
(`leg3/SolTrigger/`), a little state machine — DISABLED,
ARMED, TRIGGERED, COOLDOWN — driven by a loop that reads one
line at a time and dispatches it. Arm it, fire it ("SOL_PRIMARY
TRIGGERED!"), then it cools down: three counts, 2, 1, 0, and
then it re-arms itself. The quiet parts matter as much as the
loud ones: firing while not armed does nothing, cooling down
while not triggered does nothing, and updating while not in
cooldown does nothing. The commands are exact too — ARM and
Fire are both invalid, and an empty line is an invalid command,
not ignored the way Oracle Out ignores it. The banner even
keeps the original's own wording, "State: IDLE," though the
trigger really starts DISABLED. Verified side by side on
fourteen scripted sessions — stdout and stderr match exactly.
Full run now **62 of 62 in 2m 52s** (log:
`full-run-2026-11-29-sol-cs.log`).

Twenty-sixth C# mimic, same day: **VibeCodeAcademyAI**
(`leg3/VibeCode/`), the academy itself — two courses, C++
Fundamentals with four lessons and Python Fundamentals with
two, a menu to view them, enter one, check your progress, or
take the coding quiz. The quiz is the easy part — the right
way to print Hello World is `cout << "Hello World";`, worth
100 points. The hard part was the input: every number is read
the way C++ reads an integer, and a bad read leaves the stream
failed until it is cleared — so a bad answer to "Mark lesson
completed?" makes the menu print "Please enter a number." on
its next turn, before it throws the bad line away. The C#
does the same, and the sessions prove it, including the ones
with a single bad letter and a number followed by garbage.
Progress prints as a plain double too, so one lesson of six
is 16.6667%. Verified side by side on twenty scripted
sessions — stdout and stderr match exactly. Full run now **63
of 63 in 2m 54s** (log: `full-run-2026-11-29-vibe-cs.log`).

Twenty-seventh C# mimic, same day: **PlatinumDomeAI**
(`leg3/PlatinumDome/`), the protective dome — four sensors
across four zones, a threat engine that reads them and sorts
each one (under 50 NONE, under 65 LOW, under 80 MODERATE,
under 95 HIGH, the rest CRITICAL), with a recommendation for
each, a log entry for anything MODERATE or worse, and a full
alert for HIGH or worse while alerts are on. The menu does the
rest: dashboard, dome status, perimeter on and off, layers
clamped between 1 and 10, event history, manual events,
exporting the log to a file, toggling alerts. The one thing
that cannot match byte for byte is the readings themselves —
the original draws them fresh from the operating system every
run, so they are random in both languages. What was proved
instead is that the rules hold: every reading lands between 0
and 100 with two decimals, every classification follows its
reading, and the log and alert lines appear exactly when the
severity says they should. Eighteen deterministic sessions
match exactly, timestamps aside, and the analysis checks out
in shape across five runs in both languages. Full run now **64
of 64 in 2m 58s** (log: `full-run-2026-11-29-plat-cs.log`).

Twenty-eighth C# mimic, same day: **Cloud9AI99**
(`leg3/Cloud9/`), the intelligence platform — a memory that
remembers key and value pairs and saves them to a file, four
agents (ORCHESTRATOR, ANALYST, BUILDER, GUARDIAN), a task
manager, and a rule-based intelligence engine that listens
for words. Say hello and it answers, "Cloud9AI99 online. How
can I assist?" Ask for the status, ask it to think, ask for
help, mention the cloud — each gets its own answer, and
anything else gets the default. Task priority is clamped
between 1 and 10, so 99 becomes 10 and 0 becomes 1, and a bad
number is asked again — "Enter a valid number." — without
reprinting the menu. The memory is the part that had to be
exact: it is saved as `"key" "value"` on a line, with the
quotes and backslashes escaped, and a memory saved in one run
is there when the next run starts. That was proved both ways
— a plain pair, and one with quotes and a backslash in it,
coming back exactly as it went in. Twenty-one sessions match
exactly, and the memory persists across runs exactly too.
Full run now **65 of 65 in 2m 57s** (log:
`full-run-2026-11-29-cloud9-cs.log`).

Twenty-ninth C# mimic, same day: **ObserverEngine**
(`leg3/Observer/`), the last of the thirty tracker
projects. Seven states — NO_SIGNAL, SIGNAL_ACTIVE,
SIGNAL_DRIFT, SIGNAL_DROP, ANOMALY_DETECTED, LIKELY_COERCION,
SEARCH_ZONE_EXPANSION — and a loop that reads a line at a
time, lowercases it, and dispatches it. Type `help` and it
lists the commands, `state` and it tells you where it stands,
`simulate` and it injects one sample signal — "SampleSignal"
with confidence 0 — then walks the states in order: ACTIVE,
DRIFT, DROP, ANOMALY_DETECTED, SEARCH_ZONE_EXPANSION, back to
NO_SIGNAL. LIKELY_COERCION is a state the engine knows but
never reaches here. One quirk worth knowing: shutting down
happens twice — once when the exit command runs it, and once
more when main runs it after the loop ends — both print the
shutdown line and the state change to NO_SIGNAL. Then it
prints "Press Enter to exit..." with no newline and waits for
a key, which returns at once on a closed input. Eleven
sessions match exactly. **Every one of the thirty tracker
projects now has a C# mimic.** Full run now **66 of 66 in
2m 58s** (log: `full-run-2026-11-29-observer-cs.log`).

The one-screen hub page is built (same day, artifact slug
`one-screen-hub`): the shareable-page version from the sketch.
`hub.py` now writes `results.json` on every full run (each
project's leg, build, run, pass/fail, last line, and seconds),
and `make_screen_data.py` turns it into `screen-data.json`,
adding the five that cannot run here, shown honestly. The
page was built from the fresh 66 of 66 run of 2026-11-29
19:05 EST (3m 4s, log `full-run-2026-11-29-page.log`): three
bands, one per leg, each project a tile with its status dot,
run time, last line, and repo link; search and filters; tap
a tile for the details. It pictures the last real run and
refreshes only when the hub runs again and the page is
regenerated — there is no live "Run all" button, which the
sketch reserved for a later server-backed version.

Thirtieth C# mimic, same day: **Call_VarsAI14**
(`leg3/CallVarsAI14/`), the Synthetic AI VR Engine, the
first mimic from outside the thirty tracker projects. main()
is a straight line: initialize, solve "perimeter" from a=3
and b=4, shut down. Solving for the perimeter first solves
for c — the Pythagorean gives 5 — and then 3 + 4 + 5 is 12.
The whole engine came across: the equation solver with its
three equations (Pythagorean, Area, Perimeter), the AI
engine with its line-at-a-time loop, the memory of key and
value pairs, the orchestrator that dispatches commands, the
loop that ticks, the rasterizer with its Bresenham line, and
the VR pieces — a device with two eyes, a renderer with a
copper colour, an engine that turns, and an input that says
hello and goodbye. The two math headers both define a Vec3
and a Matrix4 and no C++ file includes both — Math3D.h is
included by nothing at all — so they live in separate
namespaces here, and their cos(90°) artifacts differ and
both are kept (MathTypes gives -4.37114e-08, Math3D gives
7.54979e-08). The AIEngine's shutdown prints every time it
is called, with no guard, so shutting one down and letting
it go out of scope prints the line twice. The orchestrator
reads a command the way a string stream does — two words,
then the rest of the line, with one leading space stripped
— and its word checks are case-sensitive, so "Hello" with a
capital H is not a greeting. The main output matches
exactly, and a test driver covering the classes main()
never calls — the AI engine and its loop, the orchestrator's
full command set, the loop, the VR engine at 90, 0 and 90
degrees again, the input, the device, the rasterizer's
8x4 picture, both RotationY(90) matrices, and the memory
file — matches exactly too. Full run now **67 of 67 in
3m 2s** (log: `full-run-2026-11-29-cv14-cs.log`). The page
was refreshed from this run, so it now shows 67 of 67.

Thirty-first C# mimic, same day: **AI MAN**
(`leg3/AiMan/`), OMNI MAN v5.2, the Hardened Risk +
Cryptographic Integrity Edition — the crypto one. The
CryptoVault is real in both languages, not a stub: SHA-256
and AES-256-GCM, the same algorithms either side, so the
same input hashes the same way and the same key, nonce and
plaintext encrypt to the same bytes. All five SHA-256 test
vectors match OpenSSL byte for byte, and the AES cipher
and tag match too, including the empty-message case. The
vault's master key is drawn fresh from the operating
system every run in both, and the ledger's hashes are fed
by timestamps, so a ledger hash differs run to run in both
— what is checked is the shape: 64 hex characters, each
block pointing at the one before it, and verifyChain saying
VALID. The rest matches with timestamps and hashes
normalized: the four trade tests (15% passes, 30% over the
equity limit, a zero portfolio, 20% over the crypto limit),
the risk report (mean 0.004900, standard deviation
0.009911, Sharpe 7.7211, value at risk 1.6304%, beta
1.1986, max drawdown 160.0000%), the integrity check, the
ledger with its twelve entries, and the shutdown line. The
risk box is ragged in the original — its rows are 58 or 59
characters under a 64-character frame — and the port keeps
that. The guards are all there, in order, including the
leverage branch that can never fire (a trade big enough to
push leverage past 2x trips the exposure limit first).
Full run now **68 of 68 in 3m 3s** (log:
`full-run-2026-11-29-aiman-cs.log`). The page was
refreshed from this run, so it now shows 68 of 68.

Thirty-second C# mimic, same day: **TheTransMuterAI**
(`leg3/TransMuter/`), the AI code optimizer — the smallest
mimic since MemNon, 81 lines. A dummy AI model that only
checks whether its file exists, a dummy inference engine
that averages its inputs, and a run function that ties
them together with a Result that is either a score or an
error. The model never reads the file; the file the hub
puts in the run folder is empty — zero bytes — and that is
enough. The score is the average of ten floats, 0.1 through
1.0, added in order in single precision: the sum lands
exactly on 5.5, the average on 0.55, printed with four
decimals as 0.5500. All four ways it can run match exactly
— with the model there, without it (the error goes to the
error stream, exit 1), with the model path from the
argument, and with that argument pointing at nothing. One
catch found and fixed while verifying: the C++ counts the
program name in its argument count, so its first real
argument is argv[1]; C# does not, so the same argument is
args[0] — the first build read the wrong one and failed
when the model came from the argument, and the diff caught
it. The inference-failed error exists in the original but
main() can never reach it — the features are always ten
numbers — and it is ported anyway, proved by the test
driver calling predict with nothing in it. Full run now
**69 of 69 in 3m 5s** (log:
`full-run-2026-11-29-transmuter-cs.log`). The page was
refreshed from this run, so it now shows 69 of 69.

Thirty-third C# mimic, same day: **QT** (`leg3/Qt/`),
the Quantum Theory Engine. A state made of labelled
components with amplitudes, a normalize that divides by
the square root of the sum of the squared amplitudes, and
a measure that draws a random number and collapses the
state to the one it falls in. The randomness is the same
generator in both: the C++ seeds a Mersenne Twister from
the operating system, and the port carries a bit-exact
mt19937 — the same 624-word state, the same twist, the
same tempering — seeded the same way, with the same
uniform draw on top of it. The draw is the one libstdc++
makes: two 32-bit words combined low word first, divided
by 2^64, pinned down by probing the C++ with fixed seeds
and checking candidate formulas until one matched bit for
bit. With a fixed seed both programs pick the same state
(42 gives State1, 12345 gives State2, 5489 gives State0);
with a random seed both pick State0 about 31 times in
100, State1 about 55, and State2 about 14, because the
probabilities are 9, 16 and 4 parts in 29 — over a
thousand runs the original came out 320, 542 and 138,
and the port over two thousand came out 654, 1089 and
257. The part before the measurement is exact: 0.557086,
0.742781, 0.371391 — 3, 4 and 2 over the square root of
29. The collapsed state keeps its normalized amplitude;
it is never re-normalized to 1.0. Measuring an empty
state returns an empty string, and normalizing a state
whose amplitudes are all zero leaves it alone. Full run
now **70 of 70 in 3m 7s** (log:
`full-run-2026-11-29-qt-cs.log`). The page was refreshed
from this run, so it now shows 70 of 70.

Thirty-fourth C# mimic, same day: **RobotEngine**
(`leg3/Robot/`), the last one — every project in the
hub now has a C# version. Forty lines: a small AI
character with a mood that drifts toward what it
perceives, and a particle system that spawns two
particles a tick and lets them age. Five ticks, ten
lines out. Everything is float, and the float
arithmetic is the same in both: the mood starts at
0.5, each tick adds (sin(i * 0.1) - 0.5) * 0.1, clamped
to [0, 1]. The moods come out 0.45, 0.409983, 0.37985,
0.359402, 0.348344 in both — the sine pulls the mood
down a little less each tick as the angle grows, so the
mood falls and levels off. The particles' lives are
never printed, and their positions never move from the
origin; they are carried anyway, because the system is
the system. A ten-tick run checked against the original
shows the mood bottoming out and rising again —
0.346287, then 0.352751, 0.367173, 0.388908, 0.417241
— and the first particle's life after ten ticks of
losing 0.1 is not zero but -7.45058e-08, the little
float artifact of subtracting a tenth ten times. Same
in both. Full run now **71 of 71 in 3m 11s** (log:
`full-run-2026-11-29-robot-cs.log`). The page was
refreshed from this run, so it now shows 71 of 71.

Hub Dashboard (built 2026-11-29, artifact slug
`hub-dashboard`): a second page for the hub, with run
history and a progress report for every project. Data
comes from `make_dashboard_data.py`, which reads all
37 full-run logs plus `screen-data.json` and writes
`dashboard-data.json` — headline 71 of 71, a bar chart
of the 37 runs growing 36 to 71, leg cards (C++ 36/36,
Python hub.py as the uncounted runner, C# 35/35), and a
progress table for all 71 projects (runs passed, share
of all hub runs, when each joined, last run time, last
line, repo link) with search, leg filters, and sorting,
plus the five not-runnable listed honestly. Refresh
rule, same as the one-screen hub page: after each full
hub run, regenerate `dashboard-data.json` (run
`make_dashboard_data.py`) and call `artifact.edit` on
slug `hub-dashboard` naming the new totals and run
time.

A C# program joins the same way as a C++ one — `dotnet build -o {out}`,
then `dotnet {out}/<Name>.dll` — and the runner finds the SDK at
`~/.dotnet` on its own if `dotnet` is not on PATH yet. The .NET 8 SDK
lives at `~/.dotnet` (version 8.0.428). Installing it needed `TMPDIR`
pointed at the big disk — `/tmp` is a 512M tmpfs, too small for the
217MB download plus extraction.

Not runnable here (same five the proven list skips): the FoxMail web app,
OmniFlow AI web app, and CALL-VARS Audiovisual (Qt) need a server or Qt,
not a console; IceCannon is set aside; the SOL notes folder holds audit
notes, no code.

## Scripted input

## Scripted input

Menu programs get a `stdin` line in the registry — the text the runner
types for them, then closes. That is how interactive programs join the
hub without anyone sitting at the keyboard.

## How a project joins

Add one entry to `projects.json`: its name, repo, source folder, how to
build it and run it on Linux and on Windows, the output line that proves
it worked, and a timeout. Interactive menu programs need scripted input
or a demo mode before they can join.

## The three legs

- **Leg 1 — C++:** the 34 projects already live on GitHub. The hub never
  changes their code; it only builds and runs them.
- **Leg 2 — Python:** this runner (`hub.py`).
- **Leg 3 — C#:** the first program, Leg3, joined 2026-11-29 and
  passes in the hub. More C# programs follow the same pattern, built
  from scratch.

## GitHub (2026-11-29)

The hub lives at https://github.com/snjackson044-droid/three-leg-hub (main + dev). First push 2026-11-29 20:23 EST (commit 2a575670); second push the same evening (commit a3cdc988) after the C# registry entries were pointed at the repo — all 35 C# programs link there now instead of "not on GitHub yet". Latest full run: 71 of 71 in 5m 14s (log full-run-2026-11-29-links.log).
