import csv
import math
import sys
from dataclasses import dataclass
from pathlib import Path
from statistics import mean

MAX_FRAME_GAP = 0.1
STILL_HAND_SPEED = 0.05
STILL_HEAD_YAW_SPEED = 10.0
PRE_GRAB_WINDOW = 3.0
HANDS = ("left", "right")

# Mirror of AssistanceMonitor's defaults, for the offline pass.
TARGET_SCENES = ("BedroomScene", "ToiletScene")
FAILED_ATTEMPTS = 3
FAILED_WINDOW = 8.0
NO_PROGRESS_AFTER = 25.0
HEAD_SEARCH_YAW_SPEED = 70.0
HEAD_SEARCH_WINDOW = 5.0
HEAD_SEARCH_AFTER = 15.0
MAX_YAW_PER_FRAME = 20.0
MIN_STEP_INTERVAL = 8.0
MAX_LEVEL = 3


@dataclass
class Frame:
    t: float
    head_position: tuple
    head_yaw: float
    head_pitch: float
    hand_positions: dict
    grip: dict


@dataclass
class Marker:
    t: float
    name: str
    data: str


@dataclass
class Movement:
    duration: float
    yaw_speed: float
    yaw_speed_p95: float
    pitch_speed: float
    hand_speed: float
    walked: float
    still_percent: float
    yaw_range: float
    head_height: float


def yaw_pitch(qx, qy, qz, qw):
    forward_x = 2 * (qx * qz + qw * qy)
    forward_y = 2 * (qy * qz - qw * qx)
    forward_z = 1 - 2 * (qx * qx + qy * qy)
    yaw = math.degrees(math.atan2(forward_x, forward_z))
    pitch = math.degrees(math.asin(max(-1.0, min(1.0, forward_y))))
    return yaw, pitch


def angle_between(a, b):
    return abs((b - a + 180) % 360 - 180)


def percentile(values, p):
    ordered = sorted(values)
    return ordered[int(p * (len(ordered) - 1))]


def load_frames(path):
    frames = []
    with open(path) as file:
        for row in csv.DictReader(file):
            if None in row.values():
                continue
            v = {key: float(value) for key, value in row.items()}
            yaw, pitch = yaw_pitch(v["head_qx"], v["head_qy"], v["head_qz"], v["head_qw"])
            frames.append(Frame(
                t=v["t"],
                head_position=(v["head_px"], v["head_py"], v["head_pz"]),
                head_yaw=yaw,
                head_pitch=pitch,
                hand_positions={hand: (v[f"{hand}_px"], v[f"{hand}_py"], v[f"{hand}_pz"]) for hand in HANDS},
                grip={hand: v[f"{hand}_grip"] > 0.5 for hand in HANDS},
            ))
    return frames


def load_markers(path):
    with open(path) as file:
        return [Marker(float(row["t"]), row["name"], row["data"]) for row in csv.DictReader(file)]


def between(frames, start, end):
    return [frame for frame in frames if start <= frame.t <= end]


def measure(frames):
    yaw_speeds, pitch_speeds, hand_speeds, yaws = [], [], [], []
    walked = still = 0.0

    for previous, current in zip(frames, frames[1:]):
        dt = current.t - previous.t
        if not 0 < dt <= MAX_FRAME_GAP:
            continue
        yaw_speed = angle_between(previous.head_yaw, current.head_yaw) / dt
        hand_speed = max(math.dist(previous.hand_positions[hand], current.hand_positions[hand]) for hand in HANDS) / dt

        yaws.append(current.head_yaw)
        yaw_speeds.append(yaw_speed)
        pitch_speeds.append(abs(current.head_pitch - previous.head_pitch) / dt)
        hand_speeds.append(hand_speed)
        walked += math.dist(previous.head_position[::2], current.head_position[::2])
        if hand_speed < STILL_HAND_SPEED and yaw_speed < STILL_HEAD_YAW_SPEED:
            still += dt

    duration = frames[-1].t - frames[0].t
    return Movement(
        duration=duration,
        yaw_speed=mean(yaw_speeds),
        yaw_speed_p95=percentile(yaw_speeds, 0.95),
        pitch_speed=mean(pitch_speeds),
        hand_speed=mean(hand_speeds),
        walked=walked,
        still_percent=still / duration * 100,
        yaw_range=percentile(yaws, 0.95) - percentile(yaws, 0.05),
        head_height=mean(frame.head_position[1] for frame in frames),
    )


def scenes(markers):
    ends = {m.data: m.t for m in markers if m.name == "scene_ending"}
    return [(m.data, m.t, ends.get(m.data, math.inf)) for m in markers if m.name == "scene_started"]


def grip_presses(frames):
    presses, was_gripping = [], False
    for frame in frames:
        gripping = any(frame.grip.values())
        if gripping and not was_gripping:
            presses.append(frame.t)
        was_gripping = gripping
    return presses


def print_scenes(frames, markers):
    print(f"{'scene':<10}{'dur s':>7}{'yaw °/s':>9}{'p95':>6}{'pitch °/s':>11}{'hand m/s':>10}{'walked m':>10}{'still %':>9}{'yaw range':>11}{'head y':>8}")
    for name, start, end in scenes(markers):
        segment = between(frames, start, end)
        if len(segment) < 3:
            continue
        m = measure(segment)
        print(f"{name.removesuffix('Scene'):<10}{m.duration:7.1f}{m.yaw_speed:9.1f}{m.yaw_speed_p95:6.0f}{m.pitch_speed:11.1f}"
              f"{m.hand_speed:10.2f}{m.walked:10.2f}{m.still_percent:9.0f}{m.yaw_range:11.0f}{m.head_height:8.2f}")


def print_doors(frames, markers):
    starts = [m.t for m in markers if m.name == "scene_started"]
    print("\nDoors:")
    for door in (m for m in markers if m.name == "door_opened"):
        scene_start = max((t for t in starts if t <= door.t), default=frames[0].t)
        press = max((t for t in grip_presses(between(frames, scene_start, door.t))), default=door.t)
        before = measure(between(frames, press - PRE_GRAB_WINDOW, press))
        print(f"  {door.data}: opened {door.t - scene_start:.1f}s into the scene, grip held {door.t - press:.2f}s; "
              f"{PRE_GRAB_WINDOW:.0f}s before grabbing: yaw {before.yaw_speed:.0f}°/s, hand {before.hand_speed:.2f} m/s, still {before.still_percent:.0f}%")


def print_assistance(markers):
    logged = [m for m in markers if m.name in ("assist_level", "assist_reset", "assist_prompt")]
    if not logged:
        return
    starts = [m.t for m in markers if m.name == "scene_started"]
    print("\nAssistance (logged):")
    for m in logged:
        scene_start = max((t for t in starts if t <= m.t), default=0.0)
        print(f"  {m.t - scene_start:6.1f}s  {m.name:<13} {m.data}")


def yaw_delta(previous, frame):
    delta = angle_between(previous.head_yaw, frame.head_yaw)
    return 0.0 if delta > MAX_YAW_PER_FRAME else delta


def simulate_scene(frames, start, door_t):
    fired, attempts, held = [], [], {hand: False for hand in HANDS}
    yaw_window, yaw_total = [], 0.0
    level, last_step = 0, -math.inf

    def step(t, rule):
        nonlocal level, last_step
        if level >= MAX_LEVEL or t - last_step < MIN_STEP_INTERVAL:
            return
        level, last_step = level + 1, t
        fired.append((t - start, level, rule))

    for previous, frame in zip(frames, frames[1:]):
        t = frame.t
        for hand in HANDS:
            if held[hand] and not frame.grip[hand]:
                attempts = [a for a in attempts + [t] if t - a <= FAILED_WINDOW]
                if len(attempts) >= FAILED_ATTEMPTS:
                    attempts = []
                    step(t, "R1")
            held[hand] = frame.grip[hand]

        if t - start >= NO_PROGRESS_AFTER:
            step(t, "R2")

        yaw_window.append((t, yaw_delta(previous, frame)))
        yaw_total += yaw_window[-1][1]
        while t - yaw_window[0][0] > HEAD_SEARCH_WINDOW:
            yaw_total -= yaw_window.pop(0)[1]
        if t - start >= max(HEAD_SEARCH_WINDOW, HEAD_SEARCH_AFTER) and yaw_total / HEAD_SEARCH_WINDOW > HEAD_SEARCH_YAW_SPEED:
            step(t, "R3")
    return fired


def max_window_yaw(frames):
    best, window, total = 0.0, [], 0.0
    for previous, frame in zip(frames, frames[1:]):
        window.append((frame.t, yaw_delta(previous, frame)))
        total += window[-1][1]
        while frame.t - window[0][0] > HEAD_SEARCH_WINDOW:
            total -= window.pop(0)[1]
        if frame.t - frames[0].t >= HEAD_SEARCH_WINDOW:
            best = max(best, total / HEAD_SEARCH_WINDOW)
    return best


def print_simulation(frames, markers):
    print(f"\nOffline rules (R1 {FAILED_ATTEMPTS} in {FAILED_WINDOW:.0f}s, R2 {NO_PROGRESS_AFTER:.0f}s, "
          f"R3 {HEAD_SEARCH_YAW_SPEED:.0f}°/s over {HEAD_SEARCH_WINDOW:.0f}s after {HEAD_SEARCH_AFTER:.0f}s, step {MIN_STEP_INTERVAL:.0f}s):")
    print("  R1 counts every grip release before the door opened (selects aren't recorded).")
    for name, start, end in scenes(markers):
        if name not in TARGET_SCENES:
            continue
        door_t = next((m.t for m in markers if m.name == "door_opened" and start <= m.t <= end), None)
        segment = between(frames, start, door_t if door_t is not None else end)
        if len(segment) < 3:
            continue
        fired = simulate_scene(segment, start, door_t)
        door = f"door at {door_t - start:.1f}s" if door_t is not None else "no door"
        steps = ", ".join(f"L{level} {rule} at {t:.1f}s" for t, level, rule in fired) or "nothing fires"
        print(f"  {name.removesuffix('Scene'):<8} {door}, max {HEAD_SEARCH_WINDOW:.0f}s yaw {max_window_yaw(segment):.0f}°/s: {steps}")


def main(session):
    session = Path(session)
    frames = load_frames(session / "frames.csv")
    markers = load_markers(session / "markers.csv")

    print_scenes(frames, markers)
    print_doors(frames, markers)
    presses = grip_presses(frames)
    print(f"\nGrip presses: {len(presses)} at " + ", ".join(f"{t:.1f}s" for t in presses))
    print_assistance(markers)
    print_simulation(frames, markers)


if __name__ == "__main__":
    main(sys.argv[1])
