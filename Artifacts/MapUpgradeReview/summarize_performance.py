import json
import statistics
from pathlib import Path

folder = Path(__file__).resolve().parent
read = lambda p: json.loads(p.read_text(encoding="utf-8-sig"))
baseline12 = [read(p) for p in sorted((folder / "Baseline/RenderedPerformance").glob("trial-*.json"))]
day12 = [read(p) for p in sorted((folder / "FinalDayPerformance").glob("trial-*.json"))]
base11 = read(folder / "ProbeDX11Baseline/trial-0.json")
day11 = read(folder / "ProbeDX11Day/trial-0.json")
dusk11 = read(folder / "ProbeDX11Dusk/trial-0.json")
reduced11 = read(folder / "ReducedDuskPerformance/trial-0.json")
increase = lambda new, old: round((new / old - 1) * 100, 2)
base_p95 = statistics.median(x["p95Ms"] for x in baseline12)
day_p95 = statistics.median(x["p95Ms"] for x in day12)
result = {
    "device": "Intel UHD Graphics, driver 30.0.101.1298",
    "resolution": [1920, 1080],
    "method": "Completed offscreen Camera.Render plus synchronous ReadPixels 1px; batch player, no VSync, no FPS cap. Three camera poses, 20 seconds sampled per pose after warmup. Not an interactive gameplay FPS measurement.",
    "deliveredConfiguration": {"maxLights": 8, "maxShadowLights": 1, "leafLimit": 48, "fireflyLimit": 32, "renderScale": 1, "lightTextureScale": 0.25, "bloomDownscale": "Quarter", "bloomIterations": 4, "windowsGraphicsAPI": "Unchanged automatic DX12/DX11"},
    "direct3d12": {"routeTrials": 3, "baseline": baseline12, "day": day12, "baselineMedianP95Ms": base_p95, "dayMedianP95Ms": day_p95, "dayP95IncreasePercent": increase(day_p95, base_p95)},
    "direct3d11": {"routeTrials": 1, "baseline": base11, "day": day11, "dusk": dusk11, "dayP95IncreasePercent": increase(day11["p95Ms"], base11["p95Ms"]), "duskP95IncreasePercent": increase(dusk11["p95Ms"], base11["p95Ms"])},
    "reducedLoadProbe": {"configuration": {"maxLights": 4, "maxShadowLights": 0, "leafLimit": 32, "fireflyLimit": 24}, "api": "Direct3D11", "routeTrials": 1, "dusk": reduced11, "p95IncreasePercent": increase(reduced11["p95Ms"], base11["p95Ms"]), "appliedToGameplay": False},
    "acceptance": {"p95IncreaseAtMost15Percent": False, "interactive60FPS": "Not established by this test", "status": "Visual implementation and regression checks completed; performance acceptance remains unmet. Reduced shadow/particle/light load still exceeded the relative budget, so the probe was not applied to gameplay."},
    "limitations": ["DX11 probe has one complete camera-route trial per configuration, not three trials.", "No combat, AI, saving, HUD or full game input workload in the isolated benchmark.", "Do not use Baseline/Performance, UpgradedDayPerformance or earlier diagnostic captures/results for acceptance."]
}
(folder / "performance-summary.json").write_text(json.dumps(result, indent=2), encoding="utf-8")
print(json.dumps({"dx12DayIncreasePercent": result["direct3d12"]["dayP95IncreasePercent"], "dx11DayIncreasePercent": result["direct3d11"]["dayP95IncreasePercent"], "dx11DuskIncreasePercent": result["direct3d11"]["duskP95IncreasePercent"], "reducedProbeIncreasePercent": result["reducedLoadProbe"]["p95IncreasePercent"]}, indent=2))
