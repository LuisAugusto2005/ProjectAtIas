using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Painel simples que mostra nome, descrição e botões da região selecionada
/// </summary>
public class RegionUIPanel : MonoBehaviour
{
    [Header("Referências de UI")]
    public GameObject panelRoot;
    public TMP_Text regionNameText;
    public TMP_Text regionDescriptionText;
    public Image regionIconImage; // opcional

    void Awake()
    {
        // Começa não mostrando
        if (panelRoot != null)
            panelRoot.SetActive(false);
    }

    public void Show(RegionHotspot data)
    {
        if (panelRoot != null)
            panelRoot.SetActive(true);

        if (regionNameText != null)
            regionNameText.text = data.regionName;

        if (regionDescriptionText != null)
            regionDescriptionText.text = data.description;

        if (regionIconImage != null && data.regionIcon != null)
        {
            regionIconImage.sprite = data.regionIcon;
            regionIconImage.enabled = true;
        }
        else if (regionIconImage != null)
        {
            regionIconImage.enabled = false;
        }
    }

    public void Hide()
    {
        if (panelRoot != null)
            panelRoot.SetActive(false);
    }
}
