using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShaderServant
{
	[BepInPlugin("CRC3D3.ShaderServant", "CRC3D3.ShaderServant", "1.5.0")]
	public sealed class ShaderServant : BaseUnityPlugin
	{
		private readonly FileMaterialService packs = new FileMaterialService();

		private void Awake()
		{
			packs.Load(Logger);
			RenderPipelineManager.beginCameraRendering += LegacyPass.Enqueue;
		}

		private void OnDestroy()
		{
			RenderPipelineManager.beginCameraRendering -= LegacyPass.Enqueue;
		}

		/// <summary>他のプラグインがリフレクションで呼ぶ。パックに対応するマテリアルが無ければ null</summary>
		/// <param name="floats">.mate の Float プロパティの名前と値</param>
		public Material CreateMaterial(
			string sourceFileName,
			string mateName,
			string defMaterialName,
			string shaderName,
			IEnumerable<KeyValuePair<string, float>> floats,
			Renderer renderer,
			int subMesh)
		{
			const string tag = "_NPRMAT_";
			const string suffix = "_SSKEYWORD";
			var name = Path.GetFileNameWithoutExtension(sourceFileName) ?? mateName;
			var pos = name.LastIndexOf(tag, StringComparison.OrdinalIgnoreCase);
			var source = pos < 0 ? null : packs.ByName("com3d2mod_" + name.Substring(pos + tag.Length));
			var npr = source != null;
			if (!npr)
				source = packs.ByName(defMaterialName) ?? packs.ByShader(shaderName);
			if (source == null)
				return null;

			var material = new Material(source);
			foreach (var property in floats)
			{
				var key = property.Key;
				if (key.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
					key = key.Substring(0, key.Length - suffix.Length);
				else if (npr && key.Contains("Toggle"))
					key += "_ON";
				else
					continue;

				if (property.Value == 1f)
					material.EnableKeyword(key.ToUpperInvariant());
				else
					material.DisableKeyword(key.ToUpperInvariant());
			}
			LegacyPass.Register(renderer, subMesh, material);
			return material;
		}

		/// <summary>他のプラグインがリフレクションで呼ぶ</summary>
		public Cubemap CreateCubemap(Texture2D texture)
		{
			if (texture.isReadable)
				return CubemapConverter.ByTexture2D(texture);

			var previous = RenderTexture.active;
			var buffer = RenderTexture.GetTemporary(texture.width, texture.height);
			var copy = new Texture2D(texture.width, texture.height, TextureFormat.RGBA32, false);
			try
			{
				Graphics.Blit(texture, buffer);
				RenderTexture.active = buffer;
				copy.ReadPixels(new Rect(0, 0, texture.width, texture.height), 0, 0);
				return CubemapConverter.ByTexture2D(copy);
			}
			finally
			{
				RenderTexture.active = previous;
				RenderTexture.ReleaseTemporary(buffer);
				Destroy(copy);
			}
		}
	}
}
