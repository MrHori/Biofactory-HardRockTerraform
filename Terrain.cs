using System;
using System.Collections;
using System.Collections.Generic;
using Sylves;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace Biofactory.Environment
{
	// Token: 0x0200003D RID: 61
	public class Terrain : TerrainLayer
	{
		// Token: 0x17000034 RID: 52
		// (get) Token: 0x06000194 RID: 404 RVA: 0x000051D6 File Offset: 0x000033D6
		// (set) Token: 0x06000195 RID: 405 RVA: 0x000051DE File Offset: 0x000033DE
		public int SolidVersion { get; private set; }

		// Token: 0x06000196 RID: 406 RVA: 0x0000F5DC File Offset: 0x0000D7DC
		public bool TryGetCaveMask(out Texture mask, out Vector2 maskSize)
		{
			mask = this._fogMask;
			maskSize = Vector2.one;
			if (this._fogMask == null || this._marchingSquaresGrid == null)
			{
				return false;
			}
			maskSize = new Vector2((float)this._fogMask.width, (float)this._fogMask.height);
			return maskSize.x > 0f && maskSize.y > 0f;
		}

		// Token: 0x06000197 RID: 407 RVA: 0x0000F65C File Offset: 0x0000D85C
		public void GetCameraBounds(out Vector2 min, out Vector2 max)
		{
			Vector3 position = base.transform.position;
			min = new Vector2(position.x, position.y + 0.5f);
			max = new Vector2(position.x + (float)this._marchingSquaresGrid.width, position.y + (float)this._marchingSquaresGrid.height - 0.5f);
		}

		// Token: 0x06000198 RID: 408 RVA: 0x0000F6CC File Offset: 0x0000D8CC
		protected override void Awake()
		{
			base.Awake();
			MarchingSquaresGrid marchingSquaresGrid = this._marchingSquaresGrid;
			marchingSquaresGrid.onTerrainCellUpdated = (UnityAction<Cell, MarchingSquaresGrid.CellData, bool>)Delegate.Combine(marchingSquaresGrid.onTerrainCellUpdated, new UnityAction<Cell, MarchingSquaresGrid.CellData, bool>(this.UpdateCell));
			this._marchingSquaresGrid.Initialize(this, false);
			this.UpdateCellOrigin();
			Services.Register<Terrain>(this);
		}

		// Token: 0x06000199 RID: 409 RVA: 0x000051E7 File Offset: 0x000033E7
		private void OnDestroy()
		{
			Services.Unregister<Terrain>(this);
			this.ReleaseFogOfWar();
		}

		// Token: 0x0600019A RID: 410 RVA: 0x000051F5 File Offset: 0x000033F5
		public override void Resize(int width, int height)
		{
			base.Resize(width, height);
			this.UpdateCellOrigin();
			this.ReleaseFogOfWar();
			this.CreateFogOfWar();
		}

		// Token: 0x0600019B RID: 411 RVA: 0x0000F720 File Offset: 0x0000D920
		public bool IsSolid(int worldX, int worldY)
		{
			MarchingSquaresGrid.CellData cellData;
			return this._marchingSquaresGrid.TryGetCell(worldX - this._cellOrigin.x, worldY - this._cellOrigin.y, out cellData) && cellData.IsSolid();
		}

		// Token: 0x0600019C RID: 412 RVA: 0x0000F760 File Offset: 0x0000D960
		private void UpdateCellOrigin()
		{
			Vector3 vector = base.transform.TransformPoint(Vector3.zero);
			this._cellOrigin = new Vector2Int(Mathf.FloorToInt(vector.x), Mathf.FloorToInt(vector.y));
		}

		// Token: 0x0600019D RID: 413 RVA: 0x0000F7A0 File Offset: 0x0000D9A0
		private void CreateFogOfWar()
		{
			int num = this._marchingSquaresGrid.width + 1;
			int height = this._marchingSquaresGrid.height;
			this._fogWidth = num;
			this._fogSource = new Texture2D(num, height, TextureFormat.R8, false, true);
			this._fogBytes = this._fogSource.GetPixelData<byte>(0);
			this._fogMask = new RenderTexture(num, height, 0, RenderTextureFormat.R8, RenderTextureReadWrite.Linear)
			{
				name = "FogOfWarMask",
				useMipMap = true,
				autoGenerateMips = false,
				filterMode = FilterMode.Bilinear
			};
			this._fogMask.Create();
			this.FogOfWarMaterial.mainTexture = this._fogMask;
			this.ApplyFogBlur();
			this.MarkFogBoundary();
			this.ApplyFogOfWar();
			this.FitFogQuad();
		}

		// Token: 0x0600019E RID: 414 RVA: 0x0000F858 File Offset: 0x0000DA58
		private void ReleaseFogOfWar()
		{
			this._fogBytes = default(NativeArray<byte>);
			if (this._fogSource != null)
			{
				global::UnityEngine.Object.Destroy(this._fogSource);
			}
			if (this._fogMask != null)
			{
				this._fogMask.Release();
				global::UnityEngine.Object.Destroy(this._fogMask);
			}
			this._fogSource = null;
			this._fogMask = null;
		}

		// Token: 0x0600019F RID: 415 RVA: 0x00005211 File Offset: 0x00003411
		private void ApplyFogBlur()
		{
			if (this._fogMask != null)
			{
				this.FogOfWarMaterial.SetFloat("_Blur", this.fogBlurCells / (float)this._fogMask.width);
			}
		}

		// Token: 0x060001A0 RID: 416 RVA: 0x00005244 File Offset: 0x00003444
		public override IEnumerator SetDataRoutine(MarchingSquaresGrid.CellData[] _data)
		{
			IEnumerator routine = this._marchingSquaresGrid.SetDataRoutine(_data);
			while (routine.MoveNext())
			{
				yield return null;
			}
			int solidVersion = this.SolidVersion;
			this.SolidVersion = solidVersion + 1;
			this.ApplyFogOfWar();
			yield break;
		}

		// Token: 0x060001A1 RID: 417 RVA: 0x0000F8BC File Offset: 0x0000DABC
		private void UpdateCell(Cell cell, MarchingSquaresGrid.CellData cellData, bool applyFogOfWar)
		{
			this.UpdateFogOfWar(cell, cellData);
			LiquidManager liquidManager;
			if (applyFogOfWar && Services.TryGet<LiquidManager>(out liquidManager))
			{
				liquidManager.OnSolidChanged(new Vector2Int(cell.x + this._cellOrigin.x, cell.y + this._cellOrigin.y));
			}
			if (applyFogOfWar)
			{
				this._fogDirty = true;
				int solidVersion = this.SolidVersion;
				this.SolidVersion = solidVersion + 1;
			}
		}

		// Token: 0x060001A2 RID: 418 RVA: 0x0000525A File Offset: 0x0000345A
		private void LateUpdate()
		{
			if (!this._fogDirty)
			{
				return;
			}
			this._fogDirty = false;
			this.ApplyFogOfWar();
		}

		// Token: 0x060001A3 RID: 419 RVA: 0x0000F928 File Offset: 0x0000DB28
		private void UpdateFogOfWar(Cell cell, MarchingSquaresGrid.CellData cellData)
		{
			if (!this._fogBytes.IsCreated)
			{
				return;
			}
			int num = cell.y * this._fogWidth + cell.x;
			if (num >= this._fogBytes.Length)
			{
				return;
			}
			bool flag = cellData.IsSolid() || this.IsFogBoundary(cell.x, cell.y);
			this._fogBytes[num] = (flag ? byte.MaxValue : 0);
		}

		// Token: 0x060001A4 RID: 420 RVA: 0x00005272 File Offset: 0x00003472
		private bool IsFogBoundary(int x, int y)
		{
			return x <= 0 || y <= 0 || x >= this._marchingSquaresGrid.width - 1 || y >= this._marchingSquaresGrid.height - 1;
		}

		// Token: 0x060001A5 RID: 421 RVA: 0x0000F9A0 File Offset: 0x0000DBA0
		private void MarkFogBoundary()
		{
			int height = this._fogSource.height;
			for (int i = 0; i < this._fogWidth; i++)
			{
				for (int j = 0; j < height; j++)
				{
					if (this.IsFogBoundary(i, j))
					{
						this._fogBytes[j * this._fogWidth + i] = byte.MaxValue;
					}
				}
			}
		}

		// Token: 0x060001A6 RID: 422 RVA: 0x0000F9FC File Offset: 0x0000DBFC
		private void FitFogQuad()
		{
			foreach (MeshRenderer meshRenderer in global::UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
			{
				if (!(meshRenderer.sharedMaterial != this.FogOfWarMaterial))
				{
					Transform transform = meshRenderer.transform;
					Vector3 position = transform.position;
					Vector3 localScale = transform.localScale;
					position.x = base.transform.position.x + (float)this._marchingSquaresGrid.width * 0.5f;
					position.y = base.transform.position.y + (float)this._marchingSquaresGrid.height * 0.5f;
					localScale.x = (float)this._fogSource.width;
					localScale.y = (float)this._fogSource.height;
					transform.position = position;
					transform.localScale = localScale;
				}
			}
		}

		// Token: 0x060001A7 RID: 423 RVA: 0x0000FADC File Offset: 0x0000DCDC
		private void ApplyFogOfWar()
		{
			if (this._fogSource == null || this._fogMask == null)
			{
				return;
			}
			this._fogSource.Apply(false);
			this._fogBytes = this._fogSource.GetPixelData<byte>(0);
			Graphics.CopyTexture(this._fogSource, 0, 0, this._fogMask, 0, 0);
			this._fogMask.GenerateMips();
		}

		// Token: 0x060001A8 RID: 424 RVA: 0x000052A1 File Offset: 0x000034A1
		public void RefreshFogOfWar()
		{
			this.ApplyFogOfWar();
		}

		// Token: 0x060001A9 RID: 425 RVA: 0x0000FB44 File Offset: 0x0000DD44
		public Vector2 GetTerrainCellCenter(Vector2 worldSpace)
		{
			Cell cell = this._marchingSquaresGrid.WorldToCell(worldSpace);
			return base.transform.TransformPoint(new Vector3((float)cell.x, (float)cell.y, 0f));
		}

		// Token: 0x060001AA RID: 426 RVA: 0x0000FB88 File Offset: 0x0000DD88
		public int SetTerrain(Vector2 pos, TerrainBlock block, int size)
		{
			int num = this._marchingSquaresGrid.GetTerrainBlockIndex(block) + 1;
			return this.SetTerrainID(pos, (byte)num, size, null);
		}

		// Token: 0x060001AB RID: 427 RVA: 0x0000FBB0 File Offset: 0x0000DDB0
		public int SetTerrainID(Vector2 pos, byte value, int size, List<Recipe> minedRecipes = null)
		{
			int num = 0;
			int num2;
			int num3;
			this.GetBrushOrigin(pos, size, out num2, out num3);
			for (int i = 0; i < size; i++)
			{
				int j = 0;
				while (j < size)
				{
					Vector2 vector = base.transform.TransformPoint(new Vector3((float)(num2 + i), (float)(num3 + j), 0f));
					TerrainBlock terrainBlockAtPosition = this._marchingSquaresGrid.GetTerrainBlockAtPosition(vector);
					if (!terrainBlockAtPosition)
					{
						goto IL_0098;
					}
					if (value == 0)
					{
						Recipe recipe = (terrainBlockAtPosition.NoRefund ? null : Services.Get<DataRegistryManager>().GetBlockRecipe(terrainBlockAtPosition));
						if (recipe != null && minedRecipes != null)
						{
							minedRecipes.Add(recipe);
							goto IL_0098;
						}
						goto IL_0098;
					}
					IL_0090:
					j++;
					continue;
					IL_0098:
					if (this._marchingSquaresGrid.SetTerrainID(vector, (int)value))
					{
						num++;
						goto IL_0090;
					}
					goto IL_0090;
				}
			}
			return num;
		}

		// Token: 0x060001AC RID: 428 RVA: 0x0000FC80 File Offset: 0x0000DE80
		public bool IsTerrainInBrush(Vector2 pos, int size)
		{
			int num;
			int num2;
			this.GetBrushOrigin(pos, size, out num, out num2);
			for (int i = 0; i < size; i++)
			{
				for (int j = 0; j < size; j++)
				{
					Vector2 vector = base.transform.TransformPoint(new Vector3((float)(num + i), (float)(num2 + j), 0f));
					if (this._marchingSquaresGrid.GetTerrainBlockAtPosition(vector))
					{
						return true;
					}
				}
			}
			return false;
		}

		// Token: 0x060001AD RID: 429 RVA: 0x0000FCEC File Offset: 0x0000DEEC
		public Vector2 GetBrushCenter(Vector2 pos, int size)
		{
			int num;
			int num2;
			this.GetBrushOrigin(pos, size, out num, out num2);
			float num3 = (float)(size - 1) * 0.5f;
			return base.transform.TransformPoint(new Vector3((float)num + num3, (float)num2 + num3, 0f));
		}

		// Token: 0x060001AE RID: 430 RVA: 0x0000FD34 File Offset: 0x0000DF34
		public void GetBrushCells(Vector2 pos, int size, List<Vector2> cells)
		{
			cells.Clear();
			int num;
			int num2;
			this.GetBrushOrigin(pos, size, out num, out num2);
			for (int i = 0; i < size; i++)
			{
				for (int j = 0; j < size; j++)
				{
					Vector2 vector = base.transform.TransformPoint(new Vector3((float)(num + i), (float)(num2 + j), 0f));
					cells.Add(vector);
				}
			}
		}

		// Token: 0x060001AF RID: 431 RVA: 0x0000FD98 File Offset: 0x0000DF98
		private void GetBrushOrigin(Vector2 pos, int size, out int originX, out int originY)
		{
			Vector3 vector = base.transform.InverseTransformPoint(new Vector3(pos.x, pos.y, 0f));
			float num = (float)(size - 1) * 0.5f - 0.5f;
			originX = Mathf.FloorToInt(vector.x - num);
			originY = Mathf.FloorToInt(vector.y - num);
		}

		// Token: 0x17000035 RID: 53
		// (get) Token: 0x060001B0 RID: 432 RVA: 0x000052A9 File Offset: 0x000034A9
		public override bool IsBackgroundLayer
		{
			get
			{
				return false;
			}
		}

		// Token: 0x060001B1 RID: 433 RVA: 0x0000FDF8 File Offset: 0x0000DFF8
		public override MarchingSquaresGrid.CellData SampleValueFromCell(Cell cell)
		{
			Vector2 vector = new Vector2((float)(this._marchingSquaresGrid.width / 2), (float)this._marchingSquaresGrid.height * 0.5f);
			Vector2 vector2 = new Vector2((float)cell.x, (float)cell.y);
			Vector2 vector3 = vector - vector2;
			vector3.x /= 2f;
			float num = vector3.magnitude - 20f;
			MarchingSquaresGrid.CellData cellData;
			if (num < 0f)
			{
				if (Mathf.PerlinNoise((float)cell.x * 0.11f, (float)cell.y * 0.11f) * 5f - num < 2.5f)
				{
					cellData.index = 1;
				}
				else
				{
					cellData.index = 0;
				}
				return cellData;
			}
			num /= 20f;
			num = Mathf.Clamp01(num);
			float num2 = 0.02f;
			float num3 = 0.25f;
			int num4 = 4;
			float num5 = 2f;
			float num6 = 0.5f;
			float num7 = 123.4f;
			float num8 = 567.8f;
			float num9 = 0f;
			float num10 = num2;
			float num11 = 1f;
			float num12 = 0f;
			for (int i = 0; i < num4; i++)
			{
				float num13 = ((float)cell.x + num7 + (float)i * 7.3f) * num10;
				float num14 = ((float)cell.y + num8 + (float)i * 3.1f) * num10;
				float num15 = Mathf.PerlinNoise(num13, num14);
				num9 += num15 * num11;
				num12 += num11;
				num10 *= num5;
				num11 *= num6;
			}
			float num16 = 0.5f;
			if (num12 > 0.0001f)
			{
				num16 = num9 / num12;
			}
			num16 = Mathf.Lerp(1f, num16, num);
			cellData.index = ((num16 > num3) ? 1 : 0);
			return cellData;
		}

		// Token: 0x040001C9 RID: 457
		[SerializeField]
		private Material FogOfWarMaterial;

		// Token: 0x040001CA RID: 458
		[SerializeField]
		private float fogBlurCells = 1.6f;

		// Token: 0x040001CB RID: 459
		private Texture2D _fogSource;

		// Token: 0x040001CC RID: 460
		private RenderTexture _fogMask;

		// Token: 0x040001CD RID: 461
		private NativeArray<byte> _fogBytes;

		// Token: 0x040001CE RID: 462
		private int _fogWidth;

		// Token: 0x040001CF RID: 463
		private bool _fogDirty;

		// Token: 0x040001D1 RID: 465
		private Vector2Int _cellOrigin;
	}
}
