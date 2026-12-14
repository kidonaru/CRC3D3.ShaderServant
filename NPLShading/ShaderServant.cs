using System;
using System.IO;
using BepInEx;
using CRC3D3.ModItemExplorer.Plugin;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShaderServant
{
	[BepInPlugin("CRC3D3.ShaderServant", "CRC3D3.ShaderServant", "1.5.0")]
	[BepInDependency(MyPluginInfo.PLUGIN_GUID)]
	public sealed class ShaderServant : BaseUnityPlugin, IMaterialProvider
	{
		private readonly FileMaterialService packs = new FileMaterialService();

		private void Awake()
		{
			packs.Load(Logger);
			ModelLoader.MaterialProvider = this;
			RenderPipelineManager.beginCameraRendering += LegacyPass.Enqueue;
		}

		private void OnDestroy()
		{
			RenderPipelineManager.beginCameraRendering -= LegacyPass.Enqueue;
			if (ReferenceEquals(ModelLoader.MaterialProvider, this))
				ModelLoader.MaterialProvider = null;
		}

		public Material CreateMaterial(MateData mate, Renderer renderer, int subMesh)
		{
			const string tag = "_NPRMAT_";
			const string suffix = "_SSKEYWORD";
			var name = Path.GetFileNameWithoutExtension(mate.SourceFileName) ?? mate.Name;
			var pos = name.LastIndexOf(tag, StringComparison.OrdinalIgnoreCase);
			var source = pos < 0 ? null : packs.ByName("com3d2mod_" + name.Substring(pos + tag.Length));
			var npr = source != null;
			if (!npr)
				source = packs.ByName(mate.DefMaterialName) ?? packs.ByShader(mate.ShaderName);
			if (source == null)
				return null;

			var material = new Material(source);
			foreach (var property in mate.Properties)
			{
				if (property.Kind != MatePropertyKind.Float)
					continue;
				var key = property.Name;
				if (key.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
					key = key.Substring(0, key.Length - suffix.Length);
				else if (npr && key.Contains("Toggle"))
					key += "_ON";
				else
					continue;

				if (property.Float == 1f)
					material.EnableKeyword(key.ToUpperInvariant());
				else
					material.DisableKeyword(key.ToUpperInvariant());
			}
			LegacyPass.Register(renderer, subMesh, material);
			return material;
		}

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
