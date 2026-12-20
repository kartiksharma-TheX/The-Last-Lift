using System.Collections.Generic;
using UnityEngine;

namespace LastLift.Horror
{
    public enum EventCategory { Reflection, Weight, Light, Audio, Architecture, Identity, Technology, Physical }

    public class ParanormalEventDef
    {
        public string Id;
        public EventCategory Category;
        public float FearThreshold;   // minimum fear for this event to be eligible
        public float Weight = 1f;     // relative pick probability
        public float Duration = 3f;
        public string ClipKey = "";
        public bool OneShotPerRun;

        public ParanormalEventDef(string id, EventCategory cat, float fearMin, float weight, float dur, string clip, bool once = false)
        {
            Id = id; Category = cat; FearThreshold = fearMin; Weight = weight; Duration = dur; ClipKey = clip; OneShotPerRun = once;
        }
    }

    /// <summary>
    /// The 50 authored paranormal events from the design bible, as data.
    /// Every entry is playable: the Director routes each category to a concrete
    /// effect handler, so no event is a dead entry in a list.
    /// </summary>
    public static class ParanormalEventLibrary
    {
        public static readonly List<ParanormalEventDef> All = new List<ParanormalEventDef>
        {
            // --- 1-8: reflections and mirrors
            new ParanormalEventDef("reflection_desync",       EventCategory.Reflection,   0f,  1.0f, 6f,  "whisper_low"),
            new ParanormalEventDef("reflection_delay",        EventCategory.Reflection,  10f,  1.0f, 5f,  ""),
            new ParanormalEventDef("reflection_extra_person", EventCategory.Reflection,  35f,  1.2f, 4f,  "breath_sharp", true),
            new ParanormalEventDef("reflection_wrong_room",   EventCategory.Reflection,  45f,  1.0f, 5f,  "drone_rise"),
            new ParanormalEventDef("reflection_blackout",     EventCategory.Reflection,  55f,  0.8f, 2f,  "click_heavy"),
            new ParanormalEventDef("mirror_fog",              EventCategory.Reflection,  25f,  0.9f, 7f,  ""),
            new ParanormalEventDef("mirror_handprint",        EventCategory.Reflection,  40f,  0.9f, 6f,  "drip"),
            new ParanormalEventDef("mirror_turns_head",       EventCategory.Reflection,  60f,  1.1f, 3f,  "breath_sharp"),

            // --- 9-14: weight and the passenger sensor
            new ParanormalEventDef("weight_phantom_73kg",     EventCategory.Weight,      5f,   1.3f, 8f,  "sensor_alert"),
            new ParanormalEventDef("weight_creep",            EventCategory.Weight,     15f,   1.1f, 10f, ""),
            new ParanormalEventDef("weight_overload",         EventCategory.Weight,     30f,   0.9f, 6f,  "alarm_bell"),
            new ParanormalEventDef("heartbeat_extra",         EventCategory.Weight,     20f,   1.2f, 9f,  "heartbeat_slow"),
            new ParanormalEventDef("thermal_phantom",         EventCategory.Weight,     28f,   1.0f, 7f,  "sensor_alert"),
            new ParanormalEventDef("counter_flicker_12",      EventCategory.Weight,     40f,   0.9f, 5f,  "static_burst"),

            // --- 15-22: light
            new ParanormalEventDef("light_flicker",           EventCategory.Light,       0f,   1.4f, 2.5f, "buzz"),
            new ParanormalEventDef("light_kill",              EventCategory.Light,      12f,   1.1f, 1.8f, "click_heavy"),
            new ParanormalEventDef("light_red_only",          EventCategory.Light,      25f,   0.9f, 8f,  ""),
            new ParanormalEventDef("light_strobe",            EventCategory.Light,      45f,   0.8f, 2f,  "static_burst"),
            new ParanormalEventDef("light_shadow_walk",       EventCategory.Light,      35f,   1.0f, 4f,  "step_distant"),
            new ParanormalEventDef("light_cold_blue",         EventCategory.Light,      18f,   0.8f, 10f, "drone_rise"),
            new ParanormalEventDef("light_flashlight_die",    EventCategory.Light,      30f,   1.0f, 3f,  "click_heavy"),
            new ParanormalEventDef("light_under_door",        EventCategory.Light,      50f,   0.9f, 5f,  "step_distant"),

            // --- 23-31: audio
            new ParanormalEventDef("footsteps_above",         EventCategory.Audio,       0f,   1.3f, 6f,  "step_ceiling"),
            new ParanormalEventDef("breathing_behind",        EventCategory.Audio,      15f,   1.2f, 4f,  "breath_slow"),
            new ParanormalEventDef("whisper_name",            EventCategory.Audio,      30f,   1.1f, 5f,  "whisper_low"),
            new ParanormalEventDef("phone_ring",              EventCategory.Audio,      20f,   1.0f, 7f,  "phone_ring"),
            new ParanormalEventDef("radio_false_sarah",       EventCategory.Audio,      35f,   1.0f, 9f,  "radio_static"),
            new ParanormalEventDef("knock_from_inside",       EventCategory.Audio,      25f,   1.0f, 4f,  "knock"),
            new ParanormalEventDef("music_box",               EventCategory.Audio,      40f,   0.8f, 12f, "music_box"),
            new ParanormalEventDef("cable_snap",              EventCategory.Audio,      22f,   0.9f, 2f,  "metal_creak"),
            new ParanormalEventDef("distant_scream",          EventCategory.Audio,      55f,   0.7f, 3f,  "scream_far"),

            // --- 32-37: architecture
            new ParanormalEventDef("nonexistent_floor_call",  EventCategory.Architecture, 10f, 1.1f, 6f,  "phone_ring"),
            new ParanormalEventDef("door_opens_alone",        EventCategory.Architecture, 18f, 1.0f, 4f,  "door_slide"),
            new ParanormalEventDef("corridor_extends",        EventCategory.Architecture, 45f, 0.8f, 6f,  "drone_rise"),
            new ParanormalEventDef("apt_number_changes",      EventCategory.Architecture, 38f, 0.9f, 5f,  "static_burst"),
            new ParanormalEventDef("ceiling_drip_invert",     EventCategory.Architecture, 42f, 0.8f, 6f,  "drip"),
            new ParanormalEventDef("room_disappears",         EventCategory.Architecture, 60f, 0.7f, 5f,  "drone_rise"),

            // --- 38-44: identity / technology
            new ParanormalEventDef("cctv_future_footage",     EventCategory.Technology,  30f,   1.0f, 8f,  "static_burst"),
            new ParanormalEventDef("medical_record_second",   EventCategory.Identity,    35f,   1.0f, 6f,  "paper"),
            new ParanormalEventDef("id_card_mismatch",        EventCategory.Identity,    25f,   1.1f, 5f,  "paper"),
            new ParanormalEventDef("voice_imitation",         EventCategory.Identity,    50f,   1.0f, 6f,  "whisper_low"),
            new ParanormalEventDef("dispatch_desync",         EventCategory.Identity,    40f,   0.9f, 9f,  "radio_static"),
            new ParanormalEventDef("photo_extra_person",      EventCategory.Identity,    33f,   1.0f, 6f,  "static_burst"),
            new ParanormalEventDef("name_on_wall",            EventCategory.Identity,    45f,   0.8f, 7f,  "whisper_low"),

            // --- 45-50: physical
            new ParanormalEventDef("furniture_moved",         EventCategory.Physical,    15f,   1.0f, 4f,  "metal_creak"),
            new ParanormalEventDef("cabin_vibration",         EventCategory.Physical,    10f,   1.1f, 3f,  "lift_motor"),
            new ParanormalEventDef("door_slam",               EventCategory.Physical,    35f,   0.9f, 1.5f, "door_close"),
            new ParanormalEventDef("lift_stops_between",      EventCategory.Physical,    30f,   0.8f, 5f,  "lift_start"),
            new ParanormalEventDef("ceiling_movement",        EventCategory.Physical,    42f,   0.9f, 6f,  "step_ceiling"),
            new ParanormalEventDef("false_survivor",          EventCategory.Physical,    55f,   0.7f, 10f, "knock")
        };

        public static ParanormalEventDef ById(string id)
        {
            for (int i = 0; i < All.Count; i++) if (All[i].Id == id) return All[i];
            return null;
        }

        public static int Count => All.Count;
    }
}
