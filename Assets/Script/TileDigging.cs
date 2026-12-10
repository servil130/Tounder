using UnityEngine;
using UnityEngine.Tilemaps;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class TileDigging : MonoBehaviour
{
    [Header("Referensi")]
    [SerializeField] private Tilemap[] groundTilemaps;
    [SerializeField] private Camera mainCamera;

    [Header("Pengaturan Gali")]
    [SerializeField] private float digRange = 4.5f;
    [SerializeField] private float timeToBreak = 0.35f;

    private Vector3Int currentTargetCell;
    private Vector3 hoveredCellCenter;
    private bool hasHoveredTile;
    private bool isWithinRange;
    private float digTimer;

    private void Awake()
    {
        if (mainCamera == null) mainCamera = Camera.main;
    }

    private void Update()
    {
        if (groundTilemaps == null || groundTilemaps.Length == 0 || mainCamera == null) return;

        Vector2 mouseScreenPos = GetMouseScreenPosition();
        float camDepth = Mathf.Abs(mainCamera.transform.position.z);
        Vector3 mouseWorldPos = mainCamera.ScreenToWorldPoint(new Vector3(mouseScreenPos.x, mouseScreenPos.y, camDepth));
        mouseWorldPos.z = 0f;

        Vector3Int cellPos = groundTilemaps[0].WorldToCell(mouseWorldPos);
        cellPos.z = 0;

        Tilemap targetTilemap = null;
        foreach (Tilemap tm in groundTilemaps)
        {
            if (tm != null && tm.HasTile(cellPos))
            {
                targetTilemap = tm;
                break;
            }
        }

        hasHoveredTile = targetTilemap != null;

        if (!hasHoveredTile)
        {
            digTimer = 0f;
            return;
        }

        hoveredCellCenter = targetTilemap.GetCellCenterWorld(cellPos);
        isWithinRange = Vector2.Distance(transform.position, hoveredCellCenter) <= digRange;

        if (IsLeftMouseHeld() && isWithinRange)
        {
            if (cellPos != currentTargetCell)
            {
                currentTargetCell = cellPos;
                digTimer = 0f;
            }

            digTimer += Time.deltaTime;
            if (digTimer >= timeToBreak)
            {
                targetTilemap.SetTile(cellPos, null);
                digTimer = 0f;
            }
        }
        else
        {
            digTimer = 0f;
        }
    }

    private Vector2 GetMouseScreenPosition()
    {
#if ENABLE_INPUT_SYSTEM
        return Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
#else
        return Input.mousePosition;
#endif
    }

    private bool IsLeftMouseHeld()
    {
#if ENABLE_INPUT_SYSTEM
        return Mouse.current != null && Mouse.current.leftButton.isPressed;
#else
        return Input.GetMouseButton(0);
#endif
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, digRange);

        if (hasHoveredTile)
        {
            Gizmos.color = isWithinRange ? Color.green : Color.red;
            Gizmos.DrawWireCube(hoveredCellCenter, Vector3.one);
        }
    }
}