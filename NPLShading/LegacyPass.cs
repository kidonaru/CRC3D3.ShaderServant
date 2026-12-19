using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ShaderServant
{
	// URP が自動で描画しない旧 ForwardBase パスだけを追加する。
	internal sealed class LegacyPass : ScriptableRenderPass
	{
		private static readonly LegacyPass Opaque = new LegacyPass(RenderPassEvent.AfterRenderingOpaques);
		private static readonly LegacyPass Transparent = new LegacyPass(RenderPassEvent.AfterRenderingTransparents);
		private static readonly ShaderTagId LightMode = new ShaderTagId("LightMode");
		private static readonly int CameraDepthTexture = Shader.PropertyToID("_CameraDepthTexture");
		private readonly List<LegacyDraw> visible = new List<LegacyDraw>();
		private readonly Plane[] planes = new Plane[6];

		private LegacyPass(RenderPassEvent stage) => renderPassEvent = stage;

		internal static void Register(Renderer renderer, int subMesh, Material material)
		{
			var depthPass = FindPass(material, new ShaderTagId("ShadowCaster"));
			for (var i = 0; i < material.passCount; i++)
			{
				if (material.shader.FindPassTagValue(i, LightMode) != new ShaderTagId("ForwardBase"))
					continue;
				var draw = renderer.gameObject.AddComponent<LegacyDraw>();
				draw.Target = renderer;
				draw.Material = material;
				draw.SubMesh = subMesh;
				draw.Pass = i;
				draw.DepthPass = depthPass;
				depthPass = -1;
			}
		}

		private static int FindPass(Material material, ShaderTagId lightMode)
		{
			for (var i = 0; i < material.passCount; i++)
			{
				if (material.shader.FindPassTagValue(i, LightMode) == lightMode)
					return i;
			}
			return -1;
		}

		internal static void Enqueue(ScriptableRenderContext context, Camera camera)
		{
			if (LegacyDraw.Active.Count == 0)
				return;
			var data = camera.GetComponent<UniversalAdditionalCameraData>();
			var renderer = data != null ? data.scriptableRenderer : UniversalRenderPipeline.asset.scriptableRenderer;
			renderer.EnqueuePass(Opaque);
			renderer.EnqueuePass(Transparent);
		}

		public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
		{
			var camera = renderingData.cameraData.camera;
			var transparent = this == Transparent;
			GeometryUtility.CalculateFrustumPlanes(camera, planes);
			visible.Clear();
			foreach (var draw in LegacyDraw.Active)
			{
				var target = draw.Target;
				if (target == null || !target.enabled || target.forceRenderingOff || draw.Material == null ||
					(draw.Material.renderQueue > 2500) != transparent ||
					(camera.cullingMask & (1 << target.gameObject.layer)) == 0 ||
					!GeometryUtility.TestPlanesAABB(planes, target.bounds))
					continue;
				draw.Distance = (target.bounds.center - camera.transform.position).sqrMagnitude;
				visible.Add(draw);
			}
			if (visible.Count == 0)
				return;

			visible.Sort(Compare);
			var cmd = CommandBufferPool.Get("ShaderServant");
			foreach (var draw in visible)
				draw.Draw(cmd, transparent);
			if (!transparent)
				DrawPrepassDepth(cmd, ref renderingData);
			context.ExecuteCommandBuffer(cmd);
			CommandBufferPool.Release(cmd);
		}

		// 深度プリパスは URP のパスしか描かないため、そこで作った深度テクスチャに旧シェーダーの物を足す。
		// 足さないと、深度テクスチャを読む後処理が奥の景色をこの物の上に描く。
		// 不透明物の後に写した深度テクスチャ (カラー形式) には既に含まれる。
		private void DrawPrepassDepth(CommandBuffer cmd, ref RenderingData renderingData)
		{
			if (!(Shader.GetGlobalTexture(CameraDepthTexture) is RenderTexture depth) || depth.format != RenderTextureFormat.Depth)
				return;
			cmd.SetRenderTarget(depth);
			foreach (var draw in visible)
			{
				if (draw.DepthPass >= 0)
					cmd.DrawRenderer(draw.Target, draw.Material, draw.SubMesh, draw.DepthPass);
			}
			var renderer = renderingData.cameraData.renderer;
			cmd.SetRenderTarget(renderer.cameraColorTargetHandle, renderer.cameraDepthTargetHandle);
		}

		private static int Compare(LegacyDraw a, LegacyDraw b)
		{
			var queue = a.Material.renderQueue.CompareTo(b.Material.renderQueue);
			if (queue != 0)
				return queue;
			var distance = b.Distance.CompareTo(a.Distance);
			return distance != 0 ? distance : a.Pass.CompareTo(b.Pass);
		}
	}

	internal sealed class LegacyDraw : MonoBehaviour
	{
		internal static readonly List<LegacyDraw> Active = new List<LegacyDraw>();
		public Renderer Target;
		public Material Material;
		public int SubMesh;
		public int Pass;
		/// <summary>深度テクスチャへ描くパス。無ければ -1</summary>
		public int DepthPass;
		internal float Distance;

		private static readonly int Culling = Shader.PropertyToID("_Culling");
		private static readonly int ZWrite = Shader.PropertyToID("_ZWrite");
		private Material backFaces;
		private Material frontFaces;

		internal void Draw(CommandBuffer cmd, bool transparent)
		{
			// 深度を書かない両面素材は、奥の面が手前の模様を覆わないようにする。
			if (transparent && Material.HasProperty(Culling) && Material.GetFloat(Culling) == (float)CullMode.Off &&
				Material.HasProperty(ZWrite) && Material.GetFloat(ZWrite) == 0f)
			{
				if (backFaces == null)
				{
					backFaces = new Material(Material);
					backFaces.SetFloat(Culling, (float)CullMode.Front);
					frontFaces = new Material(Material);
					frontFaces.SetFloat(Culling, (float)CullMode.Back);
				}
				cmd.DrawRenderer(Target, backFaces, SubMesh, Pass);
				cmd.DrawRenderer(Target, frontFaces, SubMesh, Pass);
				return;
			}
			cmd.DrawRenderer(Target, Material, SubMesh, Pass);
		}

		private void OnDestroy()
		{
			Destroy(backFaces);
			Destroy(frontFaces);
		}

		private void OnEnable() => Active.Add(this);
		private void OnDisable() => Active.Remove(this);
	}
}
