using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using BepInEx;
using BepInEx.Logging;
using UnityEngine;

namespace ShaderServant
{
	internal sealed class FileMaterialService
	{
		private readonly Dictionary<string, Material> names = new Dictionary<string, Material>(StringComparer.OrdinalIgnoreCase);
		private readonly Dictionary<string, Material> shaders = new Dictionary<string, Material>(StringComparer.OrdinalIgnoreCase);

		internal Material ByName(string name) => names.TryGetValue(name, out var mat) ? mat : null;
		internal Material ByShader(string name) => shaders.TryGetValue(name, out var mat) ? mat : null;

		internal void Load(ManualLogSource log)
		{
			var directory = Path.Combine(Paths.GameRootPath, "ShaderServantPacks");
			var report = new StringBuilder();
			try
			{
				Directory.CreateDirectory(directory);
				var files = Directory.GetFiles(directory);
				Array.Sort(files, StringComparer.OrdinalIgnoreCase);
				foreach (var file in files)
				{
					if (Path.GetFileName(file).Equals("ShaderReport.txt", StringComparison.OrdinalIgnoreCase))
						continue;
					AssetBundle bundle = null;
					try
					{
						bundle = AssetBundle.LoadFromFile(file);
						if (bundle == null)
						{
							log.LogWarning($"シェーダーパックを開けません: {file}");
							continue;
						}
						foreach (var mat in bundle.LoadAllAssets<Material>())
						{
							if (!mat.shader.isSupported || mat.shader.name == "Hidden/InternalErrorShader")
							{
								log.LogWarning($"未対応のシェーダーです: {mat.name} ({mat.shader.name})");
								continue;
							}
							names.TryAdd(mat.name, mat);
							shaders.TryAdd(mat.shader.name, mat);
							report.AppendLine($"{mat.shader.name}\t{mat.name}");
						}
					}
					catch (Exception e)
					{
						log.LogWarning($"シェーダーパックを読み込めません: {file} ({e.Message})");
					}
					finally
					{
						bundle?.Unload(false);
					}
				}
				log.LogInfo($"外部マテリアルを {names.Count} 件読み込みました");
				File.WriteAllText(Path.Combine(directory, "ShaderReport.txt"), report.ToString());
			}
			catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
			{
				log.LogWarning($"シェーダーフォルダーにアクセスできません: {directory} ({e.Message})");
			}
		}
	}
}
