using UnityEngine;


[CreateAssetMenu(fileName = "NewWeapon", menuName = "Inventory/Items/Weapon")]
public class WeaponDataSO : ScriptableObject
{
    public string weaponName;
    public GameObject firstPersonPrefab; // Los "brazos flotantes" + MP5
    public GameObject thirdPersonPrefab; // El arma que ven los demás

    [Header("Stats")]
    public float damage = 25f;
    public float fireRate = 0.1f; // Tiempo entre balas
    public int maxClipAmmo = 30;  // Cargador de la MP5
    public float reloadTime = 2.0f;

    [Header("Visuals & Audio")]
    public AudioClip shootSound;
    public AudioClip reloadSound;
    public ParticleSystem muzzleFlash;
}

