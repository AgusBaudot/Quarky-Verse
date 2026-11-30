using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public class QuarkyToonSoundGenerator : EditorWindow
{
    private const int SampleRate = 44100;
    private const string OutputFolder = "Assets/Audio/Generated";

    private static readonly string[] AllSoundIds =
    {
        "Quarky_Jump",
        "Quarky_Land",
        "Shrodri_Jump",
        "Shrodri_Land",
        "Swap_To_Shrodri",
        "Swap_To_Quarky",
        "Star_Collected",
        "Checkpoint_Activated",
        "Player_Respawn",
        "Player_Damage",
        "Player_Death",
        "Enemy_Alert",
        "Enemy_Hurt",
        "Character_Chatter",
        "UI_Click",
        "Pause_Open",
        "Pause_Close"
    };

    [MenuItem("QuarkyVerse/Generar Sonidos Toon + Ambiente")]
    public static void GenerateAllAndAssign()
    {
        if (!Directory.Exists(OutputFolder))
        {
            Directory.CreateDirectory(OutputFolder);
        }

        // Movimiento y habilidades
        SaveWav("Quarky_Jump", GenerateBouncyJump(210f, 660f, 0.26f, 18f));
        SaveWav("Quarky_Land", GenerateSquishLand(175f, 52f, 0.16f));
        SaveWav("Shrodri_Jump", GenerateGhostChirp(310f, 890f, 0.30f));
        SaveWav("Shrodri_Land", GenerateSpectralPoof(0.22f));
        SaveWav("Swap_To_Shrodri", GenerateQuantumSwap(true, 0.32f));
        SaveWav("Swap_To_Quarky", GenerateQuantumSwap(false, 0.28f));

        // Progreso y checkpoints
        SaveWav("Star_Collected", GenerateStarFanfare());
        SaveWav("Checkpoint_Activated", GenerateChimePair(783.99f, 1174.66f, 0.38f));
        SaveWav("Player_Respawn", GenerateRespawnSweep(0.42f));

        // Daño, muerte, enemigos y parloteo toon
        SaveWav("Player_Damage", GenerateToonDamage(0.30f));
        SaveWav("Player_Death", GenerateToonDeath(0.72f));
        SaveWav("Enemy_Alert", GenerateEnemyAlert(0.28f));
        SaveWav("Enemy_Hurt", GenerateEnemyHurt(0.24f));
        SaveWav("Character_Chatter", GenerateToonGibberish(0.45f));

        // Interfaz
        SaveWav("UI_Click", GenerateToonPop(520f, 840f, 0.09f));
        SaveWav("Pause_Open", GenerateChimePair(659.25f, 493.88f, 0.22f));
        SaveWav("Pause_Close", GenerateChimePair(493.88f, 739.99f, 0.22f));

        // Ambiente loopable
        SaveWav("QuarkyVerse_SceneAmbience", GenerateToonSciFiAmbience(16.0f));

        AssetDatabase.Refresh();
        AssignToSceneAudioManager();

        Debug.Log($"[QuarkyToonSoundGenerator] ¡18 audios .wav generados en '{OutputFolder}' y asignados al GameAudioManager!");
    }

    private static void AssignToSceneAudioManager()
    {
        GameAudioManager manager = UnityEngine.Object.FindObjectOfType<GameAudioManager>();
        if (manager == null)
        {
            Debug.LogWarning("[QuarkyToonSoundGenerator] Audios creados, pero no se encontró un GameAudioManager activo en la escena.");
            return;
        }

        SerializedObject so = new SerializedObject(manager);

        AudioClip ambienceClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{OutputFolder}/QuarkyVerse_SceneAmbience.wav");
        SerializedProperty bgMusicProp = so.FindProperty("_backgroundMusic");
        if (bgMusicProp != null && ambienceClip != null)
        {
            bgMusicProp.objectReferenceValue = ambienceClip;
        }

        SerializedProperty soundsProp = so.FindProperty("_sounds");
        if (soundsProp != null && soundsProp.isArray)
        {
            HashSet<string> existingIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < soundsProp.arraySize; i++)
            {
                SerializedProperty element = soundsProp.GetArrayElementAtIndex(i);
                string id = element.FindPropertyRelative("id").stringValue;
                existingIds.Add(id);

                AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{OutputFolder}/{id}.wav");
                if (clip != null)
                {
                    SerializedProperty clipsArray = element.FindPropertyRelative("clips");
                    clipsArray.arraySize = 1;
                    clipsArray.GetArrayElementAtIndex(0).objectReferenceValue = clip;
                }
            }

            // Agrega automáticamente los IDs nuevos si no estaban en el Inspector
            foreach (string id in AllSoundIds)
            {
                if (existingIds.Contains(id)) continue;

                int newIndex = soundsProp.arraySize;
                soundsProp.InsertArrayElementAtIndex(newIndex);
                SerializedProperty newElement = soundsProp.GetArrayElementAtIndex(newIndex);

                newElement.FindPropertyRelative("id").stringValue = id;
                newElement.FindPropertyRelative("volume").floatValue = 1f;
                newElement.FindPropertyRelative("pitch").floatValue = 1f;
                newElement.FindPropertyRelative("pitchVariation").floatValue = id == "Character_Chatter" ? 0.18f : 0.05f;
                newElement.FindPropertyRelative("spatialBlend").floatValue = 0f;

                AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{OutputFolder}/{id}.wav");
                if (clip != null)
                {
                    SerializedProperty clipsArray = newElement.FindPropertyRelative("clips");
                    clipsArray.arraySize = 1;
                    clipsArray.GetArrayElementAtIndex(0).objectReferenceValue = clip;
                }
            }
        }

        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(manager);
    }

    // ==========================================
    // NUEVOS EFECTOS: DAÑO, MUERTE, ENEMIGOS Y PARLOTEO
    // ==========================================

    private static float[] GenerateToonDamage(float duration)
    {
        // Golpe elástico + chispazo eléctrico corto ("¡Ouch!")
        int samples = Mathf.CeilToInt(SampleRate * duration);
        float[] data = new float[samples];
        float phase = 0f;
        System.Random rng = new System.Random(77);

        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / samples;
            float time = (float)i / SampleRate;
            float env = Mathf.Exp(-t * 9f) * Mathf.Sin(Mathf.Min(1f, t * 40f) * Mathf.PI * 0.5f);

            float buzz = Mathf.Sin(2f * Mathf.PI * 34f * time) * 85f * (1f - t);
            float freq = Mathf.Lerp(430f, 115f, Mathf.Pow(t, 0.45f)) + buzz;
            phase += freq / SampleRate;

            float wave = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * phase)) * 0.45f
                       + Mathf.Sin(2f * Mathf.PI * phase) * 0.55f;
            float spark = ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 28f) * 0.35f;

            data[i] = Mathf.Clamp((wave + spark) * env * 0.6f, -0.95f, 0.95f);
        }
        return data;
    }

    private static float[] GenerateToonDeath(float duration)
    {
        // Silbato descendente clásico de dibujo animado + "bonk" final
        int samples = Mathf.CeilToInt(SampleRate * duration);
        float[] data = new float[samples];
        float phase = 0f;

        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / samples;
            float time = (float)i / SampleRate;
            float outSample = 0f;

            if (t < 0.78f)
            {
                float slideT = t / 0.78f;
                float env = Mathf.Sin(Mathf.Min(1f, slideT * 10f) * Mathf.PI * 0.5f) * (1f - slideT * 0.35f);
                float wobble = Mathf.Sin(2f * Mathf.PI * 14f * time) * 26f;
                float freq = Mathf.Lerp(780f, 130f, Mathf.Pow(slideT, 0.75f)) + wobble;
                phase += freq / SampleRate;
                outSample = (Mathf.Sin(2f * Mathf.PI * phase) + 0.25f * Mathf.Sin(4f * Mathf.PI * phase)) * env * 0.52f;
            }
            else
            {
                // Golpe hueco cómico al tocar fondo
                float bonkT = (t - 0.78f) / 0.22f;
                float env = Mathf.Exp(-bonkT * 11f) * Mathf.Sin(Mathf.Min(1f, bonkT * 30f) * Mathf.PI * 0.5f);
                float freq = Mathf.Lerp(210f, 75f, bonkT);
                phase += freq / SampleRate;
                outSample = Mathf.Sin(2f * Mathf.PI * phase) * env * 0.68f;
            }

            data[i] = outSample;
        }
        return data;
    }

    private static float[] GenerateEnemyAlert(float duration)
    {
        // Gorjeo alienígena/robótico juguetón ("¡Bip-wop!")
        int samples = Mathf.CeilToInt(SampleRate * duration);
        float[] data = new float[samples];
        float phase = 0f;

        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / samples;
            float time = (float)i / SampleRate;
            float env = Mathf.Sin(t * Mathf.PI);

            float chirp = Mathf.Sin(2f * Mathf.PI * 18f * time) * 140f;
            float freq = (t < 0.45f ? 380f : 560f) + chirp;
            phase += freq / SampleRate;

            float raw = Mathf.Sin(2f * Mathf.PI * phase) + 0.4f * Mathf.Sin(6f * Mathf.PI * phase);
            data[i] = raw * env * 0.46f;
        }
        return data;
    }

    private static float[] GenerateEnemyHurt(float duration)
    {
        // Aplastamiento toon ("¡Squeak-pop!") cuando derrotás o golpeás a un enemigo
        int samples = Mathf.CeilToInt(SampleRate * duration);
        float[] data = new float[samples];
        float phase = 0f;

        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / samples;
            float env = Mathf.Exp(-t * 10f) * Mathf.Sin(Mathf.Min(1f, t * 35f) * Mathf.PI * 0.5f);
            float freq = t < 0.35f
                ? Mathf.Lerp(290f, 920f, t / 0.35f)
                : Mathf.Lerp(920f, 160f, (t - 0.35f) / 0.65f);

            phase += freq / SampleRate;
            float s = Mathf.Sin(2f * Mathf.PI * phase) + 0.3f * Mathf.Sin(4f * Mathf.PI * phase);
            data[i] = s * env * 0.55f;
        }
        return data;
    }

    private static float[] GenerateToonGibberish(float duration)
    {
        // Parloteo inentendible de 4 sílabas rápidas estilo Banjo-Kazooie / Animal Crossing
        int samples = Mathf.CeilToInt(SampleRate * duration);
        float[] data = new float[samples];
        float[] syllablePitches = { 440f, 540f, 480f, 610f };
        float[] formantFreqs = { 920f, 1380f, 1050f, 1620f };

        int sylCount = syllablePitches.Length;
        float sylDur = duration / sylCount;
        float phase = 0f;
        float formantPhase = 0f;

        for (int i = 0; i < samples; i++)
        {
            float time = (float)i / SampleRate;
            int idx = Mathf.Min(sylCount - 1, Mathf.FloorToInt(time / sylDur));
            float localT = (time - idx * sylDur) / sylDur;

            // Envolvente de sílaba con pequeña pausa entre palabras
            float env = localT > 0.82f ? 0f : Mathf.Sin((localT / 0.82f) * Mathf.PI);

            float pitchBend = Mathf.Sin(localT * Mathf.PI) * 55f;
            float f0 = syllablePitches[idx] + pitchBend;
            float fFormant = formantFreqs[idx] * (0.9f + 0.2f * localT);

            phase += f0 / SampleRate;
            formantPhase += fFormant / SampleRate;

            // Síntesis vocal tipo "wah-ba-da-bi"
            float carrier = Mathf.Sin(2f * Mathf.PI * phase);
            float formant = Mathf.Sin(2f * Mathf.PI * formantPhase) * (0.5f + 0.5f * carrier);
            float voice = carrier * 0.55f + formant * 0.45f;

            data[i] = voice * env * 0.52f;
        }
        return data;
    }

    // ==========================================
    // EFECTOS BASE EXISTENTES
    // ==========================================

    private static float[] GenerateBouncyJump(float startFreq, float endFreq, float duration, float wobbleRate)
    {
        int samples = Mathf.CeilToInt(SampleRate * duration);
        float[] data = new float[samples];
        float phase = 0f;

        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / samples;
            float env = Mathf.Sin(Mathf.Pow(t, 0.55f) * Mathf.PI);
            float curve = 1f - Mathf.Pow(1f - t, 2.4f);
            float wobble = Mathf.Sin(2f * Mathf.PI * wobbleRate * t * duration) * 28f * (1f - t);
            float freq = Mathf.Lerp(startFreq, endFreq, curve) + wobble;

            phase += freq / SampleRate;
            float s1 = Mathf.Sin(2f * Mathf.PI * phase);
            float s2 = Mathf.Sin(4f * Mathf.PI * phase) * 0.25f;
            data[i] = (s1 + s2) * env * 0.55f;
        }
        return data;
    }

    private static float[] GenerateSquishLand(float startFreq, float endFreq, float duration)
    {
        int samples = Mathf.CeilToInt(SampleRate * duration);
        float[] data = new float[samples];
        float phase = 0f;
        System.Random rng = new System.Random(42);

        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / samples;
            float env = Mathf.Exp(-t * 14f) * Mathf.Sin(Mathf.Min(1f, t * 25f) * Mathf.PI * 0.5f);
            float bounce = Mathf.Sin(t * Mathf.PI * 3f) * 35f * Mathf.Exp(-t * 10f);
            float freq = Mathf.Lerp(startFreq, endFreq, Mathf.Pow(t, 0.5f)) + bounce;

            phase += freq / SampleRate;
            float body = Mathf.Sin(2f * Mathf.PI * phase);
            float pop = ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 45f) * 0.25f;
            data[i] = (body + pop) * env * 0.65f;
        }
        return data;
    }

    private static float[] GenerateGhostChirp(float startFreq, float endFreq, float duration)
    {
        int samples = Mathf.CeilToInt(SampleRate * duration);
        float[] data = new float[samples];
        float phase = 0f;

        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / samples;
            float time = (float)i / SampleRate;
            float env = Mathf.Sin(Mathf.Pow(t, 0.6f) * Mathf.PI);
            float tremolo = 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * 24f * time);
            float fm = Mathf.Sin(2f * Mathf.PI * 16f * time) * 45f * t;
            float freq = Mathf.Lerp(startFreq, endFreq, Mathf.SmoothStep(0f, 1f, t)) + fm;

            phase += freq / SampleRate;
            float wave = Mathf.Sin(2f * Mathf.PI * phase) + 0.35f * Mathf.Sin(6f * Mathf.PI * phase);
            data[i] = wave * env * tremolo * 0.42f;
        }
        return data;
    }

    private static float[] GenerateSpectralPoof(float duration)
    {
        int samples = Mathf.CeilToInt(SampleRate * duration);
        float[] data = new float[samples];
        System.Random rng = new System.Random(99);
        float filtered = 0f;
        float phase = 0f;

        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / samples;
            float env = Mathf.Sin(Mathf.Pow(t, 0.45f) * Mathf.PI) * Mathf.Exp(-t * 6f);
            float white = (float)rng.NextDouble() * 2f - 1f;
            filtered = Mathf.Lerp(filtered, white, 0.14f);

            phase += Mathf.Lerp(620f, 280f, t) / SampleRate;
            float shimmer = Mathf.Sin(2f * Mathf.PI * phase) * 0.3f;
            data[i] = (filtered * 0.8f + shimmer) * env * 0.55f;
        }
        return data;
    }

    private static float[] GenerateQuantumSwap(bool toWave, float duration)
    {
        int samples = Mathf.CeilToInt(SampleRate * duration);
        float[] data = new float[samples];
        float p1 = 0f, p2 = 0f;

        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / samples;
            float time = (float)i / SampleRate;
            float env = Mathf.Sin(t * Mathf.PI);

            float baseFreq = toWave ? Mathf.Lerp(280f, 760f, t) : Mathf.Lerp(740f, 320f, t);
            float warble = Mathf.Sin(2f * Mathf.PI * 22f * time) * 55f;

            p1 += (baseFreq + warble) / SampleRate;
            p2 += (baseFreq * 1.498f - warble * 0.7f) / SampleRate;

            float sig = Mathf.Sin(2f * Mathf.PI * p1) * 0.6f + Mathf.Sin(2f * Mathf.PI * p2) * 0.4f;
            data[i] = sig * env * 0.5f;
        }
        return data;
    }

    private static float[] GenerateStarFanfare()
    {
        float[] notes = { 1046.50f, 1318.51f, 1567.98f, 2093.00f };
        float[] noteStarts = { 0.00f, 0.08f, 0.16f, 0.25f };
        float[] noteDurations = { 0.22f, 0.22f, 0.25f, 0.60f };

        float totalDuration = 0.90f;
        int samples = Mathf.CeilToInt(SampleRate * totalDuration);
        float[] data = new float[samples];

        for (int i = 0; i < samples; i++)
        {
            float time = (float)i / SampleRate;
            float sum = 0f;

            for (int n = 0; n < notes.Length; n++)
            {
                float localT = time - noteStarts[n];
                if (localT < 0f || localT > noteDurations[n]) continue;

                float norm = localT / noteDurations[n];
                float env = Mathf.Sin(Mathf.Min(1f, norm * 12f) * Mathf.PI * 0.5f) * Mathf.Exp(-norm * 3.8f);
                float f = notes[n];

                float tone = Mathf.Sin(2f * Mathf.PI * f * localT)
                           + 0.35f * Mathf.Sin(2f * Mathf.PI * (f * 2f) * localT)
                           + 0.15f * Mathf.Sin(2f * Mathf.PI * (f * 3f) * localT);
                sum += tone * env;
            }

            data[i] = Mathf.Clamp(sum * 0.32f, -0.95f, 0.95f);
        }
        return data;
    }

    private static float[] GenerateChimePair(float freq1, float freq2, float duration)
    {
        int samples = Mathf.CeilToInt(SampleRate * duration);
        float[] data = new float[samples];
        float split = duration * 0.42f;

        for (int i = 0; i < samples; i++)
        {
            float time = (float)i / SampleRate;
            float sum = 0f;

            if (time < duration * 0.7f)
            {
                float env1 = Mathf.Exp(-time * 12f) * Mathf.Sin(Mathf.Min(1f, time * 80f) * Mathf.PI * 0.5f);
                sum += (Mathf.Sin(2f * Mathf.PI * freq1 * time) + 0.25f * Mathf.Sin(4f * Mathf.PI * freq1 * time)) * env1;
            }

            if (time >= split)
            {
                float t2 = time - split;
                float env2 = Mathf.Exp(-t2 * 9f) * Mathf.Sin(Mathf.Min(1f, t2 * 80f) * Mathf.PI * 0.5f);
                sum += (Mathf.Sin(2f * Mathf.PI * freq2 * t2) + 0.25f * Mathf.Sin(4f * Mathf.PI * freq2 * t2)) * env2;
            }

            data[i] = sum * 0.45f;
        }
        return data;
    }

    private static float[] GenerateRespawnSweep(float duration)
    {
        int samples = Mathf.CeilToInt(SampleRate * duration);
        float[] data = new float[samples];
        float phase = 0f;

        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / samples;
            float env = Mathf.Sin(t * Mathf.PI);
            float freq = t < 0.35f
                ? Mathf.Lerp(540f, 180f, t / 0.35f)
                : Mathf.Lerp(180f, 880f, (t - 0.35f) / 0.65f);

            phase += freq / SampleRate;
            float s = Mathf.Sin(2f * Mathf.PI * phase) + 0.3f * Mathf.Sin(4f * Mathf.PI * phase);
            data[i] = s * env * 0.45f;
        }
        return data;
    }

    private static float[] GenerateToonPop(float f1, float f2, float duration)
    {
        int samples = Mathf.CeilToInt(SampleRate * duration);
        float[] data = new float[samples];
        float phase = 0f;

        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / samples;
            float env = Mathf.Sin(t * Mathf.PI);
            float freq = Mathf.Lerp(f1, f2, t);
            phase += freq / SampleRate;
            data[i] = Mathf.Sin(2f * Mathf.PI * phase) * env * 0.5f;
        }
        return data;
    }

    private static float[] GenerateToonSciFiAmbience(float duration)
    {
        int samples = Mathf.CeilToInt(SampleRate * duration);
        float[] data = new float[samples];

        float[][] chords =
        {
            new[] { 130.81f, 196.00f, 246.94f, 329.63f },
            new[] { 146.83f, 220.00f, 261.63f, 329.63f },
            new[] { 110.00f, 164.81f, 246.94f, 293.66f },
            new[] { 174.61f, 220.00f, 261.63f, 392.00f }
        };

        float[] melodyNotes =
        {
            523.25f, 659.25f, 783.99f, 659.25f, 987.77f, 783.99f, 659.25f, 523.25f,
            587.33f, 659.25f, 880.00f, 783.99f, 659.25f, 587.33f, 523.25f, 659.25f,
            493.88f, 587.33f, 659.25f, 783.99f, 987.77f, 880.00f, 783.99f, 659.25f,
            523.25f, 659.25f, 783.99f, 1046.50f, 987.77f, 783.99f, 659.25f, 587.33f
        };

        System.Random rng = new System.Random(2026);
        float windFilter = 0f;

        for (int i = 0; i < samples; i++)
        {
            float time = (float)i / SampleRate;
            float normLoop = time / duration;

            int chordIndex = Mathf.FloorToInt(time / 4.0f) % chords.Length;
            float[] chord = chords[chordIndex];
            float pad = 0f;
            float lfo = 0.85f + 0.15f * Mathf.Sin(2f * Mathf.PI * 2f * normLoop);

            for (int c = 0; c < chord.Length; c++)
            {
                float f = Mathf.Round(chord[c] * duration) / duration;
                pad += Mathf.Sin(2f * Mathf.PI * f * time) * 0.14f;
                pad += Mathf.Sin(2f * Mathf.PI * (f * 2f) * time) * 0.03f;
            }
            pad *= lfo;

            float stepDuration = 0.5f;
            int stepIdx = Mathf.FloorToInt(time / stepDuration) % melodyNotes.Length;
            float stepT = (time % stepDuration) / stepDuration;
            float blipEnv = Mathf.Sin(Mathf.Min(1f, stepT * 14f) * Mathf.PI * 0.5f) * Mathf.Exp(-stepT * 6.5f);
            float noteFreq = Mathf.Round(melodyNotes[stepIdx] * duration) / duration;
            float blip = (Mathf.Sin(2f * Mathf.PI * noteFreq * time) + 0.2f * Mathf.Sin(4f * Mathf.PI * noteFreq * time)) * blipEnv * 0.16f;

            float white = (float)rng.NextDouble() * 2f - 1f;
            windFilter = Mathf.Lerp(windFilter, white, 0.02f);
            float windMod = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 1f * normLoop);
            float wind = windFilter * windMod * 0.06f;

            data[i] = Mathf.Clamp(pad + blip + wind, -0.9f, 0.9f);
        }

        return data;
    }

    private static void SaveWav(string fileName, float[] samples)
    {
        string fullPath = Path.Combine(OutputFolder, fileName + ".wav");
        using (FileStream fs = new FileStream(fullPath, FileMode.Create))
        using (BinaryWriter writer = new BinaryWriter(fs))
        {
            int byteCount = samples.Length * 2;

            writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(36 + byteCount);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));

            writer.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
            writer.Write(16);
            writer.Write((short)1);
            writer.Write((short)1);
            writer.Write(SampleRate);
            writer.Write(SampleRate * 2);
            writer.Write((short)2);
            writer.Write((short)16);

            writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            writer.Write(byteCount);

            for (int i = 0; i < samples.Length; i++)
            {
                short pcm = (short)(Mathf.Clamp(samples[i], -1f, 1f) * short.MaxValue);
                writer.Write(pcm);
            }
        }
    }
}