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
		private readonly List<LegacyDraw> visible = new List<LegacyDraw>();
		private readonly Plane[] planes = new Plane[6];

		private LegacyPass(RenderPassEvent stage) => renderPassEvent = stage;

		internal static void Register(Renderer renderer, int subMesh, Material material)
		{
			for (var i = 0; i < material.passCount; i++)
			{
				if (material.shader.FindPassTagValue(i, LightMode) != new ShaderTagId("ForwardBase"))
					continue;
				var draw = renderer.gameObject.AddComponent<LegacyDraw>();
				draw.Target = renderer;
				draw.Material = material;
				draw.SubMesh = subMesh;
				draw.Pass = i;
			}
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
			context.ExecuteCommandBuffer(cmd);
			CommandBufferPool.Release(cmd);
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
