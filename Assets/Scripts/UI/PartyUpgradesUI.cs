using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class PartyUpgradesUI : MonoBehaviour
{
    [Header("References")]
    public CampUnitLoader unitLoader;
    [FormerlySerializedAs("gemDatabase")] public MediumDatabase mediumDatabase;
    public BattleStateManager stateManager;
    [FormerlySerializedAs("skillTreePanel")] public SomaticTreePanelUI somaticTreePanel;

    [Header("Panel")]
    public GameObject panel;
    public Button closeButton;

    [Header("Somatic Tree Screen")]
    public GameObject somaticTreeScreen;
    public Button viewSomaticTreeButton;
    public Button closeSomaticTreeButton;

    [Header("Hero Tabs")]
    public Transform heroTabContainer;
    public Button heroTabButtonPrefab;

    [Header("Stat Readout")]
    public TMP_Text heroNameText;
    public TMP_Text levelText;
    [FormerlySerializedAs("skillPointsText")] public TMP_Text somaticPointsText;
    public TMP_Text statsText;

    readonly List<Unit> _heroes = new();
    Unit _selectedHero;

    void Awake()
    {
        panel.SetActive(false);
        somaticTreeScreen.SetActive(false);
        closeButton.onClick.AddListener(Close);
        viewSomaticTreeButton.onClick.AddListener(OpenSomaticTreeScreen);
        closeSomaticTreeButton.onClick.AddListener(CloseSomaticTreeScreen);
    }

    public void Open()
    {
        _heroes.Clear();
        if (unitLoader.Tarnished != null) _heroes.Add(unitLoader.Tarnished);
        _heroes.AddRange(unitLoader.Standees);

        BuildHeroTabs();
        SelectHero(_heroes[0]);
        panel.SetActive(true);

        stateManager.TransitionTo(BattleState.BattleIdle);
    }

    public void Close()
    {
        panel.SetActive(false);
        stateManager.TransitionTo(BattleState.UnitSelected);
    }

    void BuildHeroTabs()
    {
        foreach (Transform child in heroTabContainer)
            Destroy(child.gameObject);

        foreach (Unit hero in _heroes)
        {
            Button btn = Instantiate(heroTabButtonPrefab, heroTabContainer);
            btn.GetComponentInChildren<TMP_Text>().text = hero.data.unitName;

            Unit captured = hero;
            btn.onClick.AddListener(() => SelectHero(captured));
        }
    }

    void SelectHero(Unit hero)
    {
        _selectedHero = hero;
        RefreshStatReadout();
    }

    void OpenSomaticTreeScreen()
    {
        somaticTreeScreen.SetActive(true);
        somaticTreePanel.Show(_selectedHero, mediumDatabase, RefreshAfterChange);
    }

    void CloseSomaticTreeScreen() => somaticTreeScreen.SetActive(false);

    void RefreshAfterChange()
    {
        RefreshStatReadout();
        somaticTreePanel.Refresh();
    }

    void RefreshStatReadout()
    {
        HeroSaveEntry entry = GameSession.GetOrCreateHero(_selectedHero.data.unitName);
        UnitStats stats = _selectedHero.data.GetStatsAtLevel(entry.level);
        int moveBonus = 0;

        foreach (MediumData medium in GameSession.ResolveSocketedMediums(_selectedHero.data.unitName, mediumDatabase))
        {
            foreach (MediumModifier mod in medium.modifiers)
            {
                switch (mod.stat)
                {
                    case MediumStat.Attack: stats.attack += mod.amount; break;
                    case MediumStat.Defense: stats.defense += mod.amount; break;
                    case MediumStat.MaxHp: stats.maxHp += mod.amount; break;
                    case MediumStat.Speed: stats.speed += mod.amount; break;
                    case MediumStat.Luck: stats.luck += mod.amount; break;
                    case MediumStat.MagicPower: stats.magicPower += mod.amount; break;
                    case MediumStat.MagicResist: stats.magicResist += mod.amount; break;
                    case MediumStat.MoveRange: moveBonus += mod.amount; break;
                }
            }
        }

        heroNameText.text = _selectedHero.data.unitName;
        levelText.text = $"Lv. {entry.level}";
        somaticPointsText.text = $"Somatic Points: {entry.somaticPoints}";
        statsText.text = $"HP {stats.maxHp}  ATK {stats.attack}  DEF {stats.defense}  SPD {stats.speed}  LCK {stats.luck}  MAG {stats.magicPower}  RES {stats.magicResist}  MOVE {_selectedHero.data.moveRange + moveBonus}";
    }
}
