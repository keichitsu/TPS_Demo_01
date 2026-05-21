// Desc: 武器数据配置
// Func : ScriptableObject，定义武器的所有数值参数。在 Project 窗口右键 > Create > TPS > Weapon Data 创建
// Time: 2026-05-21

using UnityEngine;

[CreateAssetMenu(fileName = "Weapon_", menuName = "TPS/Weapon Data")]
public class WeaponData : ScriptableObject
{
    [Header("Identity")]
    public string WeaponName;

    [Header("Fire")]
    public float FireRate = 0.1f;
    public float Damage = 10f;
    public float Range = 100f;
    public float Spread = 0.05f;
    public int MagazineSize = 30;
    public float ReloadTime = 2f;

    [Header("Type")]
    public WeaponType Type;
    public FireMode FireMode;

    [Header("Projectile (Type = Projectile 时有效)")]
    public GameObject BulletPrefab;
    public float BulletSpeed = 50f;

    [Header("Recoil")]
    public float RecoilVertical = 2f;
    public float RecoilHorizontal = 0.5f;
    public float RecoilRecoverySpeed = 5f;
}

public enum WeaponType { Hitscan, Projectile }
public enum FireMode { Auto, Semi, Burst }
