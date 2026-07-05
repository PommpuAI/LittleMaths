# MathSafari Progress API

> **Base URL:** `https://api.mathsafari.io/v1`  
> **Auth:** Bearer token (from existing user profile system)  
> **Content-Type:** `application/json`  
> **Timestamps:** ISO 8601, UTC  

---

## Design principle

The client already has `curriculum.json` and `topics.json` loaded locally.  
So the server never needs to return *which* activities were completed — only *how many* per topic.

The client calculates the next activity itself:
```
nextActivity = topic.activities[ topic.completed ]
```

This keeps the GET response tiny and constant-size no matter how much the user plays.

---

## Endpoints

| Method | Endpoint | Purpose |
|---|---|---|
| `GET` | `/v1/progress/{profileId}` | Sync on launch — returns topic summaries + path position |
| `POST` | `/v1/progress/{profileId}/activity` | Record one activity completion |
| `PATCH` | `/v1/progress/{profileId}/path` | Save learning-path resume point |

---

## GET `/v1/progress/{profileId}`

Called on app launch. Returns topic-level progress and the learning-path position.  
Only topics with at least one completed activity are included.

**Response `200 OK`:**
```json
{
  "path": {
    "unitId":     "unit_02",
    "activityId": "u02_a005"
  },
  "topics": {
    "t01": { "completed": 12, "stars": 28 },
    "t02": { "completed":  5, "stars": 11 },
    "t06": { "completed":  3, "stars":  7 }
  }
}
```

**Fields:**

| Field | Description |
|---|---|
| `path.unitId` | Unit to resume in learning-path mode. Null if path not started. |
| `path.activityId` | Activity to resume within that unit. |
| `topics[id].completed` | Number of unique activities completed in this topic. |
| `topics[id].stars` | Sum of best stars across all completed activities in this topic. |

**How the client uses this:**
```
// Next activity to play in a topic:
nextActivity = topic.activities[ topics[id].completed ]

// Topic progress bar:
progress = topics[id].completed / topic.totalActivities

// Topic star rating:
starPercent = topics[id].stars / (topics[id].completed × 3)
```

**Response size:** ~26 topics × ~35 bytes = under 1 KB, always.

**Merge rule on client (local wins for per-activity data):**
If local has more completions than the server, keep local.  
Server value is used for path position only if `lastPlayedUtc` is newer.

| Status | Meaning |
|---|---|
| `200` | Progress returned |
| `404` | Profile ID not found |

---

## POST `/v1/progress/{profileId}/activity`

Called immediately when the player completes an activity.

**Idempotent** — the client generates a UUID `eventId` before sending.
Retrying on network failure is safe; the server stores only one record per `eventId`.

**Request body:**
```json
{
  "eventId":         "b9e1a2c3-d4f5-4678-9012-34e5f6a7b8c9",
  "activityId":      "u01_a016",
  "unitId":          "unit_01",
  "topicId":         "t02",
  "starsEarned":     3,
  "wrongAnswers":    0,
  "durationSeconds": 45.2,
  "completedUtc":    "2026-07-05T09:12:34Z"
}
```

**Field reference:**

| Field | Type | Required | Description |
|---|---|---|---|
| `eventId` | string (UUID) | ✓ | Client-generated. Deduplication key. |
| `activityId` | string | ✓ | e.g. `u01_a016` |
| `unitId` | string | ✓ | e.g. `unit_01` |
| `topicId` | string | | e.g. `t02`. If null, server resolves topic from activityId. |
| `starsEarned` | int (0–3) | ✓ | Stars for this attempt |
| `wrongAnswers` | int | | Wrong answers in this attempt |
| `durationSeconds` | float | | Seconds from start to completion |
| `completedUtc` | string (ISO 8601) | ✓ | When the activity ended |

**Server logic for topic counters (important):**

```
if eventId already seen → return duplicate:true, stop

if activityId already completed for this profile:
    delta = max(0, newStars - previousBestStars)
    topic.stars += delta       ← update only the improvement, not the full amount
    topic.completed unchanged  ← already counted, don't increment again
else:
    topic.completed += 1
    topic.stars += newStars
    
store: eventId, activityId, bestStars
```

This prevents double-counting on replays and keeps star totals accurate.

**Response `202 Accepted`:**
```json
{
  "eventId":   "b9e1a2c3-d4f5-4678-9012-34e5f6a7b8c9",
  "duplicate": false
}
```

| Status | Meaning |
|---|---|
| `202` | Activity recorded |
| `400` | Missing required field or `starsEarned` outside 0–3 |

---

## PATCH `/v1/progress/{profileId}/path`

Saves the learning-path resume point when the player exits a session.

**Request body:**
```json
{
  "unitId":     "unit_02",
  "activityId": "u02_a005"
}
```

**Response `200 OK`:**
```json
{
  "unitId":     "unit_02",
  "activityId": "u02_a005"
}
```

| Status | Meaning |
|---|---|
| `200` | Path position saved |
| `400` | Invalid `unitId` or `activityId` format |

---

## Error Envelope

```json
{
  "error": {
    "code":    "MISSING_FIELD",
    "message": "eventId is required",
    "field":   "eventId",
    "status":  400
  }
}
```

| Status | Code | When |
|---|---|---|
| `400` | `MISSING_FIELD` | Required field absent |
| `400` | `INVALID_STARS` | `starsEarned` outside 0–3 |
| `401` | `MISSING_TOKEN` | Authorization header absent |
| `403` | `TOKEN_MISMATCH` | Token does not belong to this `profileId` |
| `404` | `PROFILE_NOT_FOUND` | No profile with that ID |
| `503` | `SERVICE_UNAVAILABLE` | Temporary outage — client queues and retries |

---

## Migration from local → backend

The game client writes every completion to a local NDJSON event journal
(`progress_events.ndjson`) in addition to the save file.
Each line is a complete `ProgressEvent` object including `topicId` and `eventId`.

When the backend is ready:

1. Read all lines from the journal
2. `POST /v1/progress/{profileId}/activity` for each event  
   (safe to send in any order — server deduplicates on `eventId`)
3. All historical progress is restored on the server with correct topic counts

No data is lost by launching without a backend first.

---

*MathSafari · Progress API · v1*
