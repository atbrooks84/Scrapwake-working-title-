using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Corner-bar arcade HUD. Builds its own UI at runtime — no prefab assembly,
/// no sprite assets, just assign the three references and play.
///
/// Layout:
///   Bottom-left:  HEALTH bar (green -> red as it drains)
///   Bottom-right: HEAT bar (cool blue -> orange; flashes red in overheat)
///   Top-right:    BOOST charge bar (cyan)
///   Bottom-center: speed readout
///
/// Everything is event-driven off ShipStatus where possible; boost and speed
/// poll the flight controller because they change every frame anyway.
///
/// Setup: add to the same Canvas as the TargetingReticle (or any Screen Space
/// Overlay canvas). Assign Ship Status, Flight Controller. That's it.
/// </summary>
public class ShipHUD : MonoBehaviour
{
    [Header("References")]
    [SerializeField] ShipStatus shipStatus;
    [SerializeField] ShipFlightController flightController;

    [Header("Bar Sizing")]
    [SerializeField] Vector2 barSize = new Vector2(260f, 18f);
    [SerializeField] float cornerMargin = 28f;

    [Header("Colors")]
    [SerializeField] Color healthHigh = new Color(0.35f, 0.95f, 0.45f);
    [SerializeField] Color healthLow = new Color(0.95f, 0.25f, 0.2f);
    [SerializeField] Color heatCool = new Color(0.35f, 0.6f, 0.95f);
    [SerializeField] Color heatHot = new Color(1f, 0.55f, 0.15f);
    [SerializeField] Color overheatFlash = new Color(1f, 0.15f, 0.1f);
    [SerializeField] Color boostColor = new Color(0.3f, 0.9f, 1f);
    [SerializeField] Color backColor = new Color(0f, 0f, 0f, 0.45f);

    [Header("Overheat Flash")]
    [SerializeField] float flashSpeed = 8f;

    Image healthFill, heatFill, boostFill;
    Text speedText, healthLabel, heatLabel, boostLabel;
    bool overheating;

    void Start()
    {
        BuildBars();

        if (shipStatus != null)
        {
            shipStatus.HealthChanged += OnHealthChanged;
            shipStatus.HeatChanged += OnHeatChanged;
            shipStatus.OverheatEntered += () => overheating = true;
            shipStatus.OverheatExited += () => overheating = false;

            OnHealthChanged(shipStatus.Health01);
            OnHeatChanged(shipStatus.Heat01);
        }
    }

    void OnDestroy()
    {
        if (shipStatus != null)
        {
            shipStatus.HealthChanged -= OnHealthChanged;
            shipStatus.HeatChanged -= OnHeatChanged;
        }
    }

    void Update()
    {
        if (flightController != null)
        {
            if (boostFill != null)
                boostFill.fillAmount = flightController.BoostCharge01;
            if (speedText != null)
                speedText.text = Mathf.RoundToInt(flightController.CurrentSpeed).ToString();
        }

        // Overheat flash overrides the heat gradient while active.
        if (overheating && heatFill != null)
        {
            float t = (Mathf.Sin(Time.time * flashSpeed) + 1f) * 0.5f;
            heatFill.color = Color.Lerp(heatHot, overheatFlash, t);
        }
    }

    void OnHealthChanged(float h01)
    {
        if (healthFill == null) return;
        healthFill.fillAmount = h01;
        healthFill.color = Color.Lerp(healthLow, healthHigh, h01);
    }

    void OnHeatChanged(float h01)
    {
        if (heatFill == null) return;
        heatFill.fillAmount = h01;
        if (!overheating)
            heatFill.color = Color.Lerp(heatCool, heatHot, h01);
    }

    // ---------------------------------------------------------------- UI build

    void BuildBars()
    {
        // Bottom-left: health.
        healthFill = MakeBar("Health", new Vector2(0f, 0f),
            new Vector2(cornerMargin, cornerMargin), out healthLabel);
        healthLabel.text = "HULL";

        // Bottom-right: heat (anchored right, grows leftward visually is fine
        // as a simple fill; keep origin left for consistency).
        heatFill = MakeBar("Heat", new Vector2(1f, 0f),
            new Vector2(-cornerMargin - barSize.x, cornerMargin), out heatLabel);
        heatLabel.text = "HEAT";

        // Top-right: boost.
        boostFill = MakeBar("Boost", new Vector2(1f, 1f),
            new Vector2(-cornerMargin - barSize.x, -cornerMargin - barSize.y), out boostLabel);
        boostLabel.text = "BOOST";
        boostFill.color = boostColor;
        boostFill.fillAmount = 1f;

        // Bottom-center: speed.
        speedText = MakeText("Speed", 30, TextAnchor.LowerCenter);
        var srt = speedText.rectTransform;
        srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0f);
        srt.pivot = new Vector2(0.5f, 0f);
        srt.anchoredPosition = new Vector2(0f, cornerMargin);
        srt.sizeDelta = new Vector2(160f, 40f);
    }

    /// <summary>Creates a labeled fill bar anchored to a screen corner.</summary>
    Image MakeBar(string name, Vector2 anchor, Vector2 offset, out Text label)
    {
        // Back plate.
        var back = new GameObject(name + "Back", typeof(Image));
        back.transform.SetParent(transform, false);
        var backImg = back.GetComponent<Image>();
        backImg.color = backColor;
        var backRt = backImg.rectTransform;
        backRt.anchorMin = backRt.anchorMax = anchor;
        backRt.pivot = new Vector2(0f, 0f);
        backRt.anchoredPosition = offset;
        backRt.sizeDelta = barSize;

        // Fill (Image type Filled, horizontal).
        var fill = new GameObject(name + "Fill", typeof(Image));
        fill.transform.SetParent(back.transform, false);
        var fillImg = fill.GetComponent<Image>();
        fillImg.color = Color.white;
        fillImg.sprite = null;
        fillImg.type = Image.Type.Filled;
        fillImg.fillMethod = Image.FillMethod.Horizontal;
        fillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
        fillImg.fillAmount = 1f;
        var fillRt = fillImg.rectTransform;
        fillRt.anchorMin = Vector2.zero;
        fillRt.anchorMax = Vector2.one;
        fillRt.offsetMin = new Vector2(2f, 2f);
        fillRt.offsetMax = new Vector2(-2f, -2f);

        // Label above the bar.
        label = MakeText(name + "Label", 14, TextAnchor.LowerLeft);
        label.transform.SetParent(back.transform, false);
        var lrt = label.rectTransform;
        lrt.anchorMin = new Vector2(0f, 1f);
        lrt.anchorMax = new Vector2(1f, 1f);
        lrt.pivot = new Vector2(0f, 0f);
        lrt.anchoredPosition = new Vector2(0f, 2f);
        lrt.sizeDelta = new Vector2(0f, 18f);

        return fillImg;
    }

    Text MakeText(string name, int size, TextAnchor align)
    {
        var go = new GameObject(name, typeof(Text));
        go.transform.SetParent(transform, false);
        var txt = go.GetComponent<Text>();
        txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        txt.fontSize = size;
        txt.alignment = align;
        txt.color = new Color(0.9f, 0.95f, 1f, 0.9f);
        txt.raycastTarget = false;
        return txt;
    }
}
