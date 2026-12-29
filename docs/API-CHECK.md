# Game names used here

Output of `python tools/api_check.py` on 2026-12-29, against clones of 86 open-source mods. It compares names only:
a match does not prove that a signature is right, nor that the mod works in the game.

```
86 mods, 403 names used by this repository
No other mod uses: GetDemandFactors, GetIndustrialDemandFactors, GetOfficeDemandFactors
Only one other mod uses: FenceData, GetSubNet, IndustrialDemandSystem, ReplaceHeightmap, RoadRight, SettingsUIKeyboardActionAttribute, SubAreaNode, industrialBuildingDemand, m_NodeRange, officeBuildingDemand
```

Names without a match in these clones, with other evidence: the three `Get...DemandFactors` getters are called with the
same signature by other public mods found with GitHub's code search.
