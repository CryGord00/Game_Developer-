using System;
using System.Collections;
using UnityEngine;

public class iTween : MonoBehaviour
{
    public enum EaseType
    {
        linear,
        easeOutQuad,
        easeInOutQuad,
        easeOutCubic,
        easeOutBack,
        easeInBack,
        easeOutElastic,
        punch
    }

    private enum TweenKind
    {
        PunchScale,
        ScaleFrom,
        ScaleTo
    }

    private TweenKind _kind;
    private Vector3 _baseScale;
    private Vector3 _fromScale;
    private Vector3 _toScale;
    private Vector3 _punchAmount;
    private float _duration = 0.5f;
    private float _delay;
    private float _elapsed;
    private EaseType _easeType = EaseType.easeOutBack;
    private bool _ignoreTimeScale = true;
    private bool _started;

    public static Hashtable Hash(params object[] args)
    {
        Hashtable table = new Hashtable(args.Length / 2);
        for (int i = 0; i < args.Length - 1; i += 2)
        {
            if (args[i] != null)
            {
                table[args[i].ToString()] = args[i + 1];
            }
        }
        return table;
    }

    public static void PunchScale(GameObject target, Vector3 amount, float time)
    {
        PunchScale(target, Hash("amount", amount, "time", time));
    }

    public static void PunchScale(GameObject target, Hashtable args)
    {
        if (target == null || args == null)
            return;

        Stop(target, TweenKind.PunchScale);

        iTween tween = target.AddComponent<iTween>();
        tween._kind = TweenKind.PunchScale;
        tween._baseScale = Vector3.one;
        tween.transform.localScale = Vector3.one;
        tween._punchAmount = ReadVector3(args, "amount", new Vector3(0.28f, 0.28f, 0.28f));
        tween._duration = Mathf.Max(0.05f, ReadFloat(args, "time", 0.45f));
        tween._delay = Mathf.Max(0f, ReadFloat(args, "delay", 0f));
        tween._ignoreTimeScale = ReadBool(args, "ignoretimescale", true);
        tween._started = true;
    }

    public static void ScaleFrom(GameObject target, Vector3 scale, float time)
    {
        ScaleFrom(target, Hash("scale", scale, "time", time, "easetype", EaseType.easeOutBack));
    }

    public static void ScaleFrom(GameObject target, Hashtable args)
    {
        if (target == null || args == null)
            return;

        Stop(target, TweenKind.ScaleFrom);

        Vector3 targetEndScale = target.transform.localScale;
        if (targetEndScale.sqrMagnitude < 0.001f)
            targetEndScale = Vector3.one;

        Vector3 startScale = ReadVector3(args, "scale", Vector3.zero);
        target.transform.localScale = startScale;

        iTween tween = target.AddComponent<iTween>();
        tween._kind = TweenKind.ScaleFrom;
        tween._baseScale = targetEndScale;
        tween._fromScale = startScale;
        tween._toScale = targetEndScale;
        tween._duration = Mathf.Max(0.05f, ReadFloat(args, "time", 0.55f));
        tween._delay = Mathf.Max(0f, ReadFloat(args, "delay", 0f));
        tween._easeType = ReadEaseType(args, "easetype", EaseType.easeOutBack);
        tween._ignoreTimeScale = ReadBool(args, "ignoretimescale", true);
        tween._started = true;
    }

    public static void ScaleTo(GameObject target, Vector3 scale, float time)
    {
        ScaleTo(target, Hash("scale", scale, "time", time, "easetype", EaseType.easeOutBack));
    }

    public static void ScaleTo(GameObject target, Hashtable args)
    {
        if (target == null || args == null)
            return;

        Stop(target, TweenKind.ScaleTo);

        Vector3 startScale = target.transform.localScale;
        Vector3 endScale = ReadVector3(args, "scale", Vector3.one);

        iTween tween = target.AddComponent<iTween>();
        tween._kind = TweenKind.ScaleTo;
        tween._baseScale = endScale;
        tween._fromScale = startScale;
        tween._toScale = endScale;
        tween._duration = Mathf.Max(0.05f, ReadFloat(args, "time", 0.45f));
        tween._delay = Mathf.Max(0f, ReadFloat(args, "delay", 0f));
        tween._easeType = ReadEaseType(args, "easetype", EaseType.easeOutBack);
        tween._ignoreTimeScale = ReadBool(args, "ignoretimescale", true);
        tween._started = true;
    }

    public static void Stop(GameObject target)
    {
        if (target == null)
            return;

        iTween[] tweens = target.GetComponents<iTween>();
        for (int i = 0; i < tweens.Length; i++)
        {
            if (tweens[i] != null)
            {
                tweens[i].RestoreScaleAndDestroy();
            }
        }
    }

    private static void Stop(GameObject target, TweenKind kind)
    {
        if (target == null)
            return;

        iTween[] tweens = target.GetComponents<iTween>();
        for (int i = 0; i < tweens.Length; i++)
        {
            if (tweens[i] != null && tweens[i]._kind == kind)
            {
                tweens[i].RestoreScaleAndDestroy();
            }
        }
    }

    private void RestoreScaleAndDestroy()
    {
        if (transform != null && _baseScale.sqrMagnitude > 0.0001f)
        {
            transform.localScale = _baseScale;
        }
        Destroy(this);
    }

    private void Update()
    {
        if (!_started)
            return;

        float dt = _ignoreTimeScale ? Time.unscaledDeltaTime : Time.deltaTime;
        if (_delay > 0f)
        {
            _delay -= dt;
            return;
        }

        _elapsed += dt;
        float t = Mathf.Clamp01(_elapsed / Mathf.Max(0.001f, _duration));

        if (_kind == TweenKind.PunchScale)
        {
            float damper = 1f - t;
            float wave = Mathf.Sin(t * Mathf.PI * 2.5f) * damper;
            transform.localScale = _baseScale + _punchAmount * wave;
        }
        else if (_kind == TweenKind.ScaleFrom || _kind == TweenKind.ScaleTo)
        {
            float eased = EvaluateEase(_easeType, t);
            transform.localScale = Vector3.LerpUnclamped(_fromScale, _toScale, eased);
        }

        if (t >= 1f)
        {
            transform.localScale = _baseScale;
            Destroy(this);
        }
    }

    public static float EvaluateEase(EaseType ease, float t)
    {
        t = Mathf.Clamp01(t);
        switch (ease)
        {
            case EaseType.easeOutBack:
                const float c1 = 1.70158f;
                const float c3 = c1 + 1f;
                float p = t - 1f;
                return 1f + c3 * p * p * p + c1 * p * p;

            case EaseType.easeInBack:
                const float b1 = 1.70158f;
                const float b3 = b1 + 1f;
                return b3 * t * t * t - b1 * t * t;

            case EaseType.easeOutElastic:
                if (t <= 0f) return 0f;
                if (t >= 1f) return 1f;
                const float c4 = (2f * Mathf.PI) / 3f;
                return Mathf.Pow(2f, -10f * t) * Mathf.Sin((t * 10f - 0.75f) * c4) + 1f;

            case EaseType.easeOutCubic:
                float u = 1f - t;
                return 1f - u * u * u;

            case EaseType.easeOutQuad:
                return 1f - (1f - t) * (1f - t);

            case EaseType.easeInOutQuad:
                return t < 0.5f ? 2f * t * t : 1f - Mathf.Pow(-2f * t + 2f, 2f) / 2f;

            case EaseType.punch:
                return Mathf.Sin(t * Mathf.PI * 2.5f) * (1f - t);

            default:
                return t;
        }
    }

    private static Vector3 ReadVector3(Hashtable args, string key, Vector3 defaultVal)
    {
        foreach (DictionaryEntry entry in args)
        {
            if (string.Equals(entry.Key.ToString(), key, StringComparison.OrdinalIgnoreCase))
            {
                if (entry.Value is Vector3 v)
                    return v;
                if (entry.Value is float f)
                    return new Vector3(f, f, f);
            }
        }
        return defaultVal;
    }

    private static float ReadFloat(Hashtable args, string key, float defaultVal)
    {
        foreach (DictionaryEntry entry in args)
        {
            if (string.Equals(entry.Key.ToString(), key, StringComparison.OrdinalIgnoreCase) && entry.Value != null)
            {
                return Convert.ToSingle(entry.Value);
            }
        }
        return defaultVal;
    }

    private static bool ReadBool(Hashtable args, string key, bool defaultVal)
    {
        foreach (DictionaryEntry entry in args)
        {
            if (string.Equals(entry.Key.ToString(), key, StringComparison.OrdinalIgnoreCase) && entry.Value != null)
            {
                return Convert.ToBoolean(entry.Value);
            }
        }
        return defaultVal;
    }

    private static EaseType ReadEaseType(Hashtable args, string key, EaseType defaultVal)
    {
        foreach (DictionaryEntry entry in args)
        {
            if (string.Equals(entry.Key.ToString(), key, StringComparison.OrdinalIgnoreCase) && entry.Value != null)
            {
                if (entry.Value is EaseType et)
                    return et;

                if (Enum.TryParse(entry.Value.ToString(), true, out EaseType parsed))
                    return parsed;
            }
        }
        return defaultVal;
    }
}
