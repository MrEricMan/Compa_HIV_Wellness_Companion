using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Swaps a text label and/or an image based on GameProgressManager.CurrentDay.
/// Add one to any object, assign the targets, and fill in the per-day entries.
/// If there's no entry for the current day, the latest entry at or before it is used.
/// </summary>
public class CalendarImgTextSwap : MonoBehaviour
{
    [Serializable]
    public class DayEntry
    {
        [Min(1)] public int day = 1;
        [TextArea(2, 6)] public string text;
        public Sprite sprite;
    }

    [Header("Targets (assign whichever you need)")]
    [SerializeField] private TMP_Text textTarget;
    [SerializeField] private Image imageTarget;

    [Header("Content per day")]
    [SerializeField] private List<DayEntry> entries = new List<DayEntry>();

    private GameProgressManager _subscribedTo;

    private void OnEnable()
    {
        _subscribedTo = GameProgressManager.Instance;
        if (_subscribedTo == null) return;

        _subscribedTo.DayChanged += OnDayChanged;
        Apply(_subscribedTo.CurrentDay);
    }

    private void OnDisable()
    {
        if (_subscribedTo != null) _subscribedTo.DayChanged -= OnDayChanged;
        _subscribedTo = null;
    }

    private void OnDayChanged(int newDay)
    {
        Apply(newDay);
    }

    private void Apply(int day)
    {
        DayEntry best = null;
        foreach (var entry in entries)
        {
            if (entry.day > day) continue;
            if (best == null || entry.day > best.day) best = entry;
        }

        if (best == null) return;

        if (textTarget != null && !string.IsNullOrEmpty(best.text))
            textTarget.text = best.text;

        if (imageTarget != null && best.sprite != null)
            imageTarget.sprite = best.sprite;
    }
}