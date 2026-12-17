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
    private readonly List<GameObject> _activeBalls = new List<GameObject>();
    private Vector3 _initialScale;
    private Vector3 _initialPosition;
    private Coroutine _fillCoroutine;
    private Coroutine _animCoroutine;
    private Coroutine _spawnRoutine;
    private void Awake()
    {
        _initialScale = _machineRoot.localScale;
        _initialPosition = _machineRoot.localPosition;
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
    }

    private void HandleMachinePrepared(MachineData machine, int index)
    {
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
            RemoveVisualBalls(5);
            PlayAnimation(SpinShakeRoutine());
        }
    }

    private void HandleMachineCleared()
    {
        ClearBalls();
        PlayAnimation(CrushAndResetRoutine());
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

    private IEnumerator CrushAndResetRoutine()
    {
        float elapsed = 0f;
        Vector3 crushedScale = new Vector3(_initialScale.x * 1.45f, _initialScale.y * 0.15f, _initialScale.z);
        GameSounds.Play(SfxType.MachineCrush);
        while (elapsed < _crushDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / _crushDuration;
            _machineRoot.localScale = Vector3.Lerp(_initialScale, crushedScale, t * t);
            yield return null;
        }

        yield return new WaitForSeconds(0.15f);
        _machineRoot.localScale = _initialScale;
    }
}