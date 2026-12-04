using System;
using System.Collections.Generic;
using UnityEngine;

namespace Biofactory.Environment
{
	// Token: 0x02000041 RID: 65
	public class TerrainBrushPreview : MonoBehaviour
	{
		// Token: 0x060001CE RID: 462 RVA: 0x00010260 File Offset: 0x0000E460
		public static TerrainBrushPreview Create()
		{
			GameObject gameObject = Resources.Load<GameObject>("Terrain/BrushPreviewCell");
			if (gameObject == null)
			{
				return null;
			}
			TerrainBrushPreview terrainBrushPreview = new GameObject("TerrainBrushPreview").AddComponent<TerrainBrushPreview>();
			terrainBrushPreview._cellPrefab = gameObject;
			terrainBrushPreview._block = new MaterialPropertyBlock();
			return terrainBrushPreview;
		}

		// Token: 0x060001CF RID: 463 RVA: 0x000053A5 File Offset: 0x000035A5
		public void MarkDirty()
		{
			this._dirty = true;
		}

		// Token: 0x060001D0 RID: 464 RVA: 0x000102A4 File Offset: 0x0000E4A4
		public void Refresh(Terrain terrain, Vector2 position, int size, float z)
		{
			Vector2 brushCenter = terrain.GetBrushCenter(position, size);
			if (!this._dirty && brushCenter == this._lastCenter)
			{
				return;
			}
			this._dirty = false;
			this._lastCenter = brushCenter;
			terrain.GetBrushCells(position, size, this._brushCells);
			while (this._cells.Count < this._brushCells.Count)
			{
				GameObject gameObject = global::UnityEngine.Object.Instantiate<GameObject>(this._cellPrefab, base.transform);
				this._cells.Add(gameObject.transform);
				this._renderers.Add(gameObject.GetComponent<MeshRenderer>());
				this._states.Add(-1);
			}
			for (int i = 0; i < this._cells.Count; i++)
			{
				bool flag = i < this._brushCells.Count;
				GameObject gameObject2 = this._cells[i].gameObject;
				if (gameObject2.activeSelf != flag)
				{
					gameObject2.SetActive(flag);
				}
				if (flag)
				{
					this._cells[i].position = new Vector3(this._brushCells[i].x, this._brushCells[i].y, z);
					TerrainBlock terrainBlockAtPosition = terrain.GetTerrainBlockAtPosition(this._brushCells[i]);
					int num = ((terrainBlockAtPosition == null) ? 0 : (terrainBlockAtPosition.IsIndestructible ? 2 : 1));
					if (this._states[i] != num)
					{
						this._states[i] = num;
						Color color = ((num == 1) ? TerrainBrushPreview.DiggableColor : ((num == 2) ? new Color(0.65f, 0.25f, 0.95f, 0.45f) : TerrainBrushPreview.BlockedColor));
						this._block.SetColor(TerrainBrushPreview.BaseColorId, color);
						this._renderers[i].SetPropertyBlock(this._block);
					}
				}
			}
		}

		// Token: 0x060001D1 RID: 465 RVA: 0x000053AE File Offset: 0x000035AE
		public void Stop()
		{
			global::UnityEngine.Object.Destroy(base.gameObject);
		}

		// Token: 0x040001DF RID: 479
		private const string PrefabPath = "Terrain/BrushPreviewCell";

		// Token: 0x040001E0 RID: 480
		private static readonly Color DiggableColor = new Color(0.42f, 0.78f, 0.35f, 0.45f);

		// Token: 0x040001E1 RID: 481
		private static readonly Color BlockedColor = new Color(0.85f, 0.25f, 0.22f, 0.45f);

		// Token: 0x040001E2 RID: 482
		private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

		// Token: 0x040001E3 RID: 483
		private readonly List<Vector2> _brushCells = new List<Vector2>();

		// Token: 0x040001E4 RID: 484
		private readonly List<Transform> _cells = new List<Transform>();

		// Token: 0x040001E5 RID: 485
		private readonly List<MeshRenderer> _renderers = new List<MeshRenderer>();

		// Token: 0x040001E6 RID: 486
		private readonly List<int> _states = new List<int>();

		// Token: 0x040001E7 RID: 487
		private MaterialPropertyBlock _block;

		// Token: 0x040001E8 RID: 488
		private GameObject _cellPrefab;

		// Token: 0x040001E9 RID: 489
		private Vector2 _lastCenter;

		// Token: 0x040001EA RID: 490
		private bool _dirty = true;
	}
}
