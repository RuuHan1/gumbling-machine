using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class MachineView : MonoBehaviour
{
    [Header("Machine Parts")]
    [SerializeField] private Transform _machineRoot;
    [SerializeField] private Transform _ballSpawnPoint;
    [SerializeField] private float _spawnHorizontalSpread = 0.6f;

    [Header("Graybox Ball Prefab")]
    [SerializeField] private GameObject _ballPrefab;
    [SerializeField] private Color _goodBallColor = new Color(0.25f, 0.78f, 0.45f);
    [SerializeField] private Color _badBallColor = new Color(0.85f, 0.28f, 0.28f);

    [Header("Timings")]
    [SerializeField] private float _totalFillDuration = 0.6f;
    [SerializeField] private float _crushDuration = 0.3f;
    [SerializeField] private float _ballSpawnInterval = 0.06f;
    [Header("Shatter & Hammer Sequence")]
    [SerializeField] private GameObject _staticGlobeObject;   // Makinenin saglam cam objesi (Globe)
    [SerializeField] private GameObject _globeShatterObject;  // Cam kirilma animasyon objesi
    [SerializeField] private Transform _hammerBoxTransform;   // Yukaridan inecek kutu
    [SerializeField] private GameObject _hammerAnimObject;    // Cekic animasyon objesi (Hammer_FX)
    [SerializeField] private Collider2D _chamberWallCollider; // Opsiyonel: darbede toplarin dagilmasi icin

    [Header("Sequence Timing & Box Motion")]
    [SerializeField] private Vector3 _boxHiddenOffset = new Vector3(0f, 6f, 0f);
    [SerializeField] private float _boxDropDuration = 0.28f;
    [SerializeField] private float _hammerImpactDelay = 0.25f;   // Cekic acildiktan cama degdigi ana kadar sure
    [SerializeField] private float _hammerTotalDuration = 0.65f; // Cekic animasyonunun toplam suresi
    [SerializeField] private float _boxRetractDelay = 0.15f;
    [SerializeField] private float _boxRetractDuration = 0.25f;
    [Header("Machine Parts")]
    [SerializeField] private SpriteRenderer _machineBodyRenderer;

    [Header("Lever Animation")]
    [SerializeField] private Animator _leverAnimator;
    [SerializeField] private string _leverPullTrigger = "Pull";
    [SerializeField] private Transform _leverTransform;
    [SerializeField] private float _leverPullDownDuration = 0.12f;
    [SerializeField] private float _leverHoldDuration = 0.08f;
    [SerializeField] private float _leverReturnDuration = 0.20f;
    private readonly List<GameObject> _activeBalls = new List<GameObject>();
    private Vector3 _boxTargetLocalPos;
    private Vector3 _boxHiddenLocalPos;
    private bool _boxPosCached;
    private Coroutine _clearSequenceCoroutine;
    private Vector3 _initialScale;
    private Vector3 _initialPosition;
    private Coroutine _fillCoroutine;
    private Coroutine _animCoroutine;
    private Coroutine _spawnRoutine;
    private Vector3 _leverInitialScale;
    private bool _leverScaleCached;
    private Coroutine _leverCoroutine;
    private int _currentHandSize = 5;

    private void Awake()
    {
        if (_machineRoot != null)
        {
            _initialScale = _machineRoot.localScale;
            _initialPosition = _machineRoot.localPosition;
        }
        CacheBoxPositions();
        ResetClearSequenceVisuals();
        CacheLeverScale();
    }

    private void OnEnable()
    {
        GameEvents.OnMachinePrepared += HandleMachinePrepared;
        GameEvents.OnMachineFilled += HandleMachineFilled;
        GameEvents.OnMachineCleared += HandleMachineCleared;
        GameEvents.OnStateChanged += HandleStateChanged;
    }

    private void OnDisable()
    {
        GameEvents.OnMachinePrepared -= HandleMachinePrepared;
        GameEvents.OnMachineFilled -= HandleMachineFilled;
        GameEvents.OnMachineCleared -= HandleMachineCleared;
        GameEvents.OnStateChanged -= HandleStateChanged;
        if (_clearSequenceCoroutine != null)
        {
            StopCoroutine(_clearSequenceCoroutine);
            _clearSequenceCoroutine = null;
        }
        ResetLeverVisual();
    }

    private void HandleMachinePrepared(MachineData machine, int index)
    {
        if (_machineBodyRenderer != null && machine != null && machine.BodySprite != null)
            _machineBodyRenderer.sprite = machine.BodySprite;
        _currentHandSize = (machine != null && machine.Rule == MachineRule.DrawFour) ? 4 : 5;
        ResetLeverVisual();
        ResetClearSequenceVisuals();
        ClearBalls();
    }

    private void HandleMachineFilled(IReadOnlyList<GumData> pool)
    {
        if (_spawnRoutine != null)
            StopCoroutine(_spawnRoutine);
        _spawnRoutine = StartCoroutine(FillBallsRoutine(pool));
    }

    private void HandleStateChanged(GameState state)
    {
        if (state == GameState.GumSelection)
        {
            RemoveVisualBalls(_currentHandSize);
            PlayLeverPull();
            PlayAnimation(SpinShakeRoutine());
        }
    }

    private void HandleMachineCleared()
    {
        if (_clearSequenceCoroutine != null)
            StopCoroutine(_clearSequenceCoroutine);

        _clearSequenceCoroutine = StartCoroutine(HammerShatterRoutine());
    }

    private IEnumerator FillBallsRoutine(IReadOnlyList<GumData> pool)
    {
        ClearBalls();
        if (_ballPrefab == null || pool.Count == 0)
            yield break;

        float delay = _totalFillDuration / pool.Count;

        for (int i = 0; i < pool.Count; i++)
        {
            Vector3 offset = new Vector3(Random.Range(-0.18f, 0.18f), 0f, 0f);
            GameObject ball = Instantiate(_ballPrefab, _ballSpawnPoint.position + offset, Quaternion.identity, transform);
            GameSounds.PlayPitched(SfxType.BallDrop, UnityEngine.Random.Range(0.9f, 1.15f));
            if (ball.TryGetComponent(out SpriteRenderer sr))
                sr.color = pool[i].GumColor;

            _activeBalls.Add(ball);
            yield return new WaitForSeconds(_ballSpawnInterval);
        }
        _spawnRoutine = null;
    }

    private void RemoveVisualBalls(int count)
    {
        for (int i = 0; i < count && _activeBalls.Count > 0; i++)
        {
            int lastIndex = _activeBalls.Count - 1;
            if (_activeBalls[lastIndex] != null)
                Destroy(_activeBalls[lastIndex]);

            _activeBalls.RemoveAt(lastIndex);
        }
    }

    private void ClearBalls()
    {
        if (_fillCoroutine != null)
        {
            StopCoroutine(_fillCoroutine);
            _fillCoroutine = null;
        }

        for (int i = 0; i < _activeBalls.Count; i++)
        {
            if (_activeBalls[i] != null)
                Destroy(_activeBalls[i]);
        }

        _activeBalls.Clear();
    }

    private void PlayAnimation(IEnumerator routine)
    {
        if (_animCoroutine != null)
            StopCoroutine(_animCoroutine);

        _machineRoot.localScale = _initialScale;
        _machineRoot.localPosition = _initialPosition;
        _animCoroutine = StartCoroutine(routine);
    }

    private IEnumerator SpinShakeRoutine()
    {
        float elapsed = 0f;
        const float duration = 0.2f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float x = Random.Range(-0.08f, 0.08f);
            _machineRoot.localPosition = _initialPosition + new Vector3(x, 0f, 0f);
            yield return null;
        }

        _machineRoot.localPosition = _initialPosition;
    }
    private void CacheBoxPositions()
    {
        if (_boxPosCached || _hammerBoxTransform == null)
            return;

        _boxTargetLocalPos = _hammerBoxTransform.localPosition;
        _boxHiddenLocalPos = _boxTargetLocalPos + _boxHiddenOffset;
        _boxPosCached = true;
    }
    private IEnumerator HammerShatterRoutine()
    {
        CacheBoxPositions();

        // 1. Kutu ekran disindan hedef konuma iner
        if (_hammerBoxTransform != null)
        {
            _hammerBoxTransform.localPosition = _boxHiddenLocalPos;
            _hammerBoxTransform.gameObject.SetActive(true);

            yield return MoveBoxRoutine(_boxHiddenLocalPos, _boxTargetLocalPos, _boxDropDuration, easeOut: true);
        }

        // 2. Cekic animasyonu aktif olur
        if (_hammerAnimObject != null)
        {
            _hammerAnimObject.SetActive(false);
            _hammerAnimObject.SetActive(true);
        }

        // 3. Cekicin cama vurdugu kareye kadar bekle
        if (_hammerImpactDelay > 0f)
            yield return new WaitForSeconds(_hammerImpactDelay);

        // 4. Darbe ani: saglam cami kapat, kirilma animasyonunu ve sesi ac
        if (_staticGlobeObject != null)
            _staticGlobeObject.SetActive(false);

        if (_globeShatterObject != null)
        {
            _globeShatterObject.SetActive(false);
            _globeShatterObject.SetActive(true);
        }

        GameSounds.Play(SfxType.MachineCrush);

        // Haznedeki toplar icin: Collider bagliysa toplar asagi dokulur, bagli degilse direkt temizlenir
        if (_chamberWallCollider != null)
            _chamberWallCollider.enabled = false;
        else
            ClearBalls();

        // 5. Cekic animasyonunun kalan suresini bekle ve cekici kapat
        float remainingHammer = Mathf.Max(0f, _hammerTotalDuration - _hammerImpactDelay);
        if (remainingHammer > 0f)
            yield return new WaitForSeconds(remainingHammer);

        if (_hammerAnimObject != null)
            _hammerAnimObject.SetActive(false);

        // 6. Kutu yukari geri cekilir
        if (_boxRetractDelay > 0f)
            yield return new WaitForSeconds(_boxRetractDelay);

        if (_hammerBoxTransform != null)
        {
            yield return MoveBoxRoutine(_boxTargetLocalPos, _boxHiddenLocalPos, _boxRetractDuration, easeOut: false);
            _hammerBoxTransform.gameObject.SetActive(false);
        }

        _clearSequenceCoroutine = null;
    }

    private IEnumerator MoveBoxRoutine(Vector3 from, Vector3 to, float duration, bool easeOut)
    {
        if (duration <= 0f)
        {
            _hammerBoxTransform.localPosition = to;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            float eased;
            if (easeOut)
            {
                float inv = 1f - t;
                eased = 1f - (inv * inv * inv); // Hizli iner, yerine sert oturur
            }
            else
            {
                eased = t * t; // Hizlanarak yukari cekilir
            }

            _hammerBoxTransform.localPosition = Vector3.LerpUnclamped(from, to, eased);
            yield return null;
        }

        _hammerBoxTransform.localPosition = to;
    }

    private void ResetClearSequenceVisuals()
    {
        if (_clearSequenceCoroutine != null)
        {
            StopCoroutine(_clearSequenceCoroutine);
            _clearSequenceCoroutine = null;
        }

        if (_staticGlobeObject != null)
            _staticGlobeObject.SetActive(true);

        if (_globeShatterObject != null)
            _globeShatterObject.SetActive(false);

        if (_hammerAnimObject != null)
            _hammerAnimObject.SetActive(false);

        if (_chamberWallCollider != null)
            _chamberWallCollider.enabled = true;

        if (_hammerBoxTransform != null)
        {
            CacheBoxPositions();
            _hammerBoxTransform.localPosition = _boxHiddenLocalPos;
            _hammerBoxTransform.gameObject.SetActive(false);
        }
    }
    private void CacheLeverScale()
    {
        if (_leverScaleCached || _leverTransform == null)
            return;

        _leverInitialScale = _leverTransform.localScale;
        _leverScaleCached = true;
    }

    private void PlayLeverPull()
    {
        if (_leverAnimator != null)
        {
            _leverAnimator.ResetTrigger(_leverPullTrigger);
            _leverAnimator.SetTrigger(_leverPullTrigger);
            return;
        }

        if (_leverTransform == null)
            return;

        CacheLeverScale();

        if (_leverCoroutine != null)
            StopCoroutine(_leverCoroutine);

        _leverCoroutine = StartCoroutine(ProceduralLeverPullRoutine());
    }

    private IEnumerator ProceduralLeverPullRoutine()
    {
        Vector3 pulledScale = new Vector3(_leverInitialScale.x, -_leverInitialScale.y, _leverInitialScale.z);

        yield return LerpLeverScale(_leverInitialScale, pulledScale, _leverPullDownDuration);

        if (_leverHoldDuration > 0f)
            yield return new WaitForSeconds(_leverHoldDuration);

        yield return LerpLeverScale(pulledScale, _leverInitialScale, _leverReturnDuration);

        _leverTransform.localScale = _leverInitialScale;
        _leverCoroutine = null;
    }

    private IEnumerator LerpLeverScale(Vector3 from, Vector3 to, float duration)
    {
        if (duration <= 0f)
        {
            _leverTransform.localScale = to;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            _leverTransform.localScale = Vector3.Lerp(from, to, t);
            yield return null;
        }

        _leverTransform.localScale = to;
    }

    private void ResetLeverVisual()
    {
        if (_leverCoroutine != null)
        {
            StopCoroutine(_leverCoroutine);
            _leverCoroutine = null;
        }

        if (_leverTransform != null && _leverScaleCached)
            _leverTransform.localScale = _leverInitialScale;
    }
}