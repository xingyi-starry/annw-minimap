# Third-party notices

The standard archive contains XingyiStarry Minimap, licensed under the MIT License.
It requires BepInEx and HarmonyX at runtime, which are not included in that archive.

The `with-BepInEx` archive additionally redistributes the official Windows x64
BepInEx 5.4.23.5 binaries without modification:

| Component | License | Source |
| --- | --- | --- |
| BepInEx 5.4.23.5 | MIT | https://github.com/BepInEx/BepInEx |
| HarmonyX 2.9.0 | MIT | https://github.com/BepInEx/HarmonyX |
| Mono.Cecil 0.10.4 | MIT | https://github.com/jbevain/cecil |
| MonoMod 22.01.29.01 | MIT | https://github.com/MonoMod/MonoMod |
| UnityDoorstop 4.5.0 | LGPL-2.1 | https://github.com/NeighTools/UnityDoorstop/tree/v4.5.0 |

License texts for bundled components are in `licenses/`. Corresponding source for
UnityDoorstop is available at the linked version tag. You may replace the bundled
Doorstop binary with a compatible modified build under its license terms.

Game assemblies are proprietary references supplied by the user's game installation
or the private build reference package. They are not redistributed in this repository
or in either release archive. BepInEx and HarmonyX are referenced for compilation;
no third-party implementation is embedded into the Minimap DLL.
