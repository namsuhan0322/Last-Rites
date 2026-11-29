using Project.Scripts.Fractures;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static BossPhase;

public class WolfBoss : Enemy
{
    [Header("멍때리는 시간")]
    [Tooltip("내려찍기 멍때리기")]
    public float stompDelay = 3f;
    [Tooltip("점프공격 멍때리기")]
    public float jump2Delay = 12f;
    [Tooltip("일반공격 멍때리기")]
    public float normalDelay = 2f;
    [Tooltip("할퀴기 멍때리기")]
    public float slashDelay = 2f;
    [Tooltip("돌진 멍때리기")]
    public float chargeDelay = 2f;
    [Tooltip("암흑탄 공격 멍때리기")]
    public float darkDelay = 2f;
    [Tooltip("스핀 멍때리기")]
    public float spinDelay = 2f;
    [Tooltip("포효후 멍때리기")]
    public float RoarDelay = 2f;
    [Tooltip("토네이도 멍때리기")]
    public float tornadoDelay = 2f;
    [Tooltip("똥장판 멍때리기")]
    public float explosionDelay = 2f;
    [Tooltip("던지기 멍때리기")]
    public float throwDelay = 2f;
    [Tooltip("2단콤보 멍때리기")]
    public float twoComboDelay;


    [Header("부위파괴")]
    [Header("오른팔 부위파괴 설정")]
    public GameObject RightHandPointCollider;
    public int RightHandPointHP = 100;
    public float breakDownTime = 5f;   // 눕고 있는 시간
    public float breakAnimTime = 1.5f; // 넘어지는 시간
    public float getUpTime = 2f;       // 일어나는 시간
    [Header("부위파괴 할퀴기 디버프")]
    public float brokenHandAnimSpeed = 0.6f;
    public float brokenHandAttackSpeedMultiplier = 0.6f;


    [Header("보스 페이즈")]
    public BossPhase currentPhase = BossPhase.Phase1;
    [Tooltip("페이즈2변환 hp퍼센트")]
    public float phase2HpPercent = 0.6f;

    [Header("1페이지 이단콤보 공격")]
    public float comboAttackCooldown = 6f;

    [Header("1페이지 할퀴기 스킬")]
    [Tooltip("할퀴기 앞쪽 범위")]
    public float slashRange = 4f;
    [Tooltip("할퀴기 양옆 범위")]
    public float slashAngle = 120f;
    [Tooltip("할퀴기 데미지")]
    public int slashDamage = 20;
    [Tooltip("할퀴기 대기시간")]
    public float slashCooldown = 3f;
    public GameObject slashIndicatorPrefab;
    public Transform clawSpawnPoint; // 손 위치
    [Tooltip("할퀴기 위험표시 앵글")]
    public float slashBaseAngle = 90f;

    [Header("1페이지 불 독 던지기")]
    public GameObject fireballPrefab;
    public GameObject poisonBallPrefab;
    public Transform throwPoint;
    public int fireDamage = 20;
    public int poisonDamage = 15;
    [Tooltip("불독 장판 크기")]
    public float throwRadius = 6f;
    public float throwCooldown = 8f;
    [Tooltip("불독 터지기 대기시간")]
    public float throwWarningTime = 1.5f;
    public GameObject throwIndicatorPrefab;
    public float poisonOuterRadius = 12f;



    [Header("1페이지 점프 공격")]
    [Tooltip("점프공격범위")]
    public float jumpAttackRange = 5f;
    [Tooltip("점프공격데미지")]
    public int jumpAttackDamage = 30;
    [Tooltip("점프 하고나서 기다리는 시간")]
    public float jumpDelay = 2.5f;
    [Tooltip("점프공격 대기시간")]
    public float jumpCooldown = 8f;
    [Tooltip("점프공격 이펙트 보정값")]
    public float jumpIndicatorScaleMultiplier = 0.7f;
    public GameObject jumpIndicatorPrefab;
    public GameObject modelRoot;


    [Header("1페이지 돌진 스킬")]
    [Tooltip("돌진대기시간")]
    public float chargeCooldown = 10f;
    [Tooltip("돌진거리")]
    public float chargeDistance = 10f;
    [Tooltip("돌진속도")]
    public float chargeSpeed = 20f;
    [Tooltip("돌진 하기 전 기다리는 시간")]
    public float chargeStartDelay = 0.5f;
    public float chargeLockTime = 2f;
    public float firstChargeStunDuration = 2f;
    public float secondChargeStunDuration = 5f;
    [Tooltip("돌진 1차때 만약에 부셔졌다면 2차 돌진때")]
    public float secondChargeBrokenSpeed = 12f;
    public float chargeIndicatorBaseLength = 7f;
    public GameObject chargeIndicatorPrefab;
    [SerializeField] private LayerMask wallLayer;

    [Header("1페이지 회오리 스킬")]
    public float tornadoSpeed = 3f;
    [Tooltip("토네이도 시간")]
    public float tornadoDuration = 5f;
    public float tornadoCooldown = 10f;
    [Tooltip("토네이도 당기는 범위")]
    public float tornadoPullRadius = 8f;
    [Tooltip("토네이도 당기는 힘")]
    public float tornadoPullForce = 15f;
    [Tooltip("토네이도 당기는 최소거리")]
    public float tornadoMinDistance = 1.5f;


    [Header("2페이지 휘두르기")]
    [Tooltip("휘두르기범위")]
    public float spinAttackRange = 5f;
    [Tooltip("휘두르기데미지")]
    public int spinAttackDamage = 35;
    [Tooltip("휘두르기 대기시간")]
    public float spinCooldown = 6f;
    public GameObject spinIndicatorPrefab;

    [Header("2페이지 암흑탄")]
    public GameObject darkProjectilePrefab;
    public Transform firePoint;
    [Tooltip("암흑탄속도")]
    public float projectileSpeed = 10f;
    [Tooltip("암흑탄퍼지는각도")]
    public float spreadAngle = 50f;
    [Tooltip("암흑탄 살아있는 시간")]
    public float projectileLifeTime = 3f;
    [Tooltip("암흑탄 대기시간")]
    public float darkShotCooldown = 5f;
    [Tooltip("암흑탄 사용 거리")]
    public float darkShotMinDistance = 5f;
    public Transform headTransform;

    [Header("2페이지 내려찍기")]
    [Tooltip("내려찍기 범위")]
    public float stompRange = 6f;
    [Tooltip("내려찍기 데미지")]
    public int stompDamage = 50;
    [Tooltip("내려찍기 대기시간")]
    public float stompCooldown = 8f;
    [Tooltip("내려찍기 위험표시시간")]
    public float stompWarningTime = 2.5f;
    public GameObject stompIndicatorPrefab;
    [Header("내려찍기 장판 연출")]
    public AnimationCurve stompFillCurve;
    public float stompGrowTime = 2.5f;

    [Header("2페이지 원형똥 할퀴기")]
    public int explosionDamage = 15;
    [Tooltip("원형똥 터지는 범위")]
    public float explosionRadius = 8f;
    public GameObject circleIndicatorPrefab;
    private WolfTelegraphs _tg;
    // 범위 표시 통일(EffectLook 부분 3c): 늑대왕 새 범위 표시 3가지 — 부분 2a 에서 범위 표시 프리팹이 연결된 칸(원 · 부채꼴 · 사각)을 같이 씀
    private WolfTelegraphs Tg => _tg ??= new WolfTelegraphs(transform, circleIndicatorPrefab, slashIndicatorPrefab, chargeIndicatorPrefab);
    [Tooltip("쿨타임")]
    public float slamExplosionCooldown = 8f;
    [Tooltip("터지는 타이머")]
    public float slamExplosionTimer = 0f;
    [Tooltip("터지는 최소 딜레이")]
    public float minExplodeDelay = 1.2f;
    [Tooltip("터지는 최대 딜레이")]
    public float maxExplodeDelay = 2.0f;
    public float indicatorBaseSize = 1f;
    public Transform leftHand;
    public Transform rightHand;

    [Header("2페이지 세르카 버전 삼각형")]
    public GameObject trianglePrefab;
    public Transform trileftHand;
    public Transform trirightHand;
    [Tooltip("손에서 나오는 삼각형 갯수")]
    public int triangleCountPerHand = 3;
    [Tooltip("삼각형 길이")]
    public float triangleLength = 8f;
    [Tooltip("삼각형 폭")]
    public  float triangleWidth = 2f;
    [Tooltip("삼각형 공격 쿨타임")]
    public  float triCooldown = 20f;
    public  LayerMask groundLayer;

    [Header("2페이지 강화 돌진")]
    [Tooltip("강화 돌진 쿨타임")]
    public float enhancedChargeCooldown = 12f;
    [Tooltip("강화 돌진 데미지")]
    public int enhancedChargeDamage = 30;
    [Tooltip("강화 돌진 똥장판 몇초씩 나가는가?")]
    public float enhancedChargeProjectileInterval = 0.25f;
    [Tooltip("강화 돌진 똥장판 갯수")]
    public int enhancedChargeProjectileCount = 6;
    [Tooltip("강화 돌진 똥 던지는 범위")]
    public float enhancedChargeThrowRadius = 6f;
    [Tooltip("강화 돌진 시간")]
    public float enhancedChargeProjectileDuration = 0.55f;
    [Tooltip("강화 돌진 똥장판 터지는 범위")]
    public float enhancedChargeExplosionRadius = 4f;
    [Tooltip("강화 돌진 똥장판 데미지")]
    public int enhancedChargeExplosionDamage = 20;
    public Transform upperBodyThrowPoint;   
    public GameObject enhancedChargeReadyIndicator;
    public GameObject enhancedChargeProjectilePrefab;
    [Tooltip("강화 돌진 부위파괴 성공시 속도")]
    public float enhancedChargeSpeedNormal = 20f;
    [Tooltip("강화 돌진 부위파괴 실패시 속도")]
    public float enhancedChargeSpeedFast = 35f;


    [Header("능지패턴")]
    [Tooltip("능지패턴 쿨타임")]
    public float lineCooldown = 10f;
    [Tooltip("능지패턴 라인 보여주는 시간")]
    public float lineWarningTime = 1f;
    [Tooltip("능지패턴 라인간격")]
    public float lineSpacing = 3f;
    [Tooltip("능지패턴 나오는 딜레이")]
    public float lineDelay = 0.5f;
    public GameObject lineIndicatorPrefab;

    [Header("Vfx")]
    public GameObject roarVFXPrefab;
    public GameObject clawVFXPrefab;
    public GameObject biteVFXPrefab;
    public GameObject spinVFXPrefab;
    public GameObject jumpVFXPrefab;
    public GameObject tornadoVFX;
    public GameObject sandstormVFXPrefab;
    public GameObject explosionVFXPrefab;
    public GameObject clawDdongVFXPrefab;
    public GameObject rightleftVFXPrefab;
    public GameObject fireVFX;
    public GameObject poisonVFX;
    public GameObject updownVFXPrefab;


    //변수들
    float jumpTimer = 0f;
    GameObject jumpIndicator;
    float slashTimer = 0f;
    GameObject slashIndicator;
    bool hasStartedCombat = false;
    bool isInvincible = false;
    float chargeTimer = 0f;
    bool isCharging = false;
    GameObject chargeIndicator;
    public float stunDuration = 5f;
    bool isStuned = false;
    float stompTimer = 0f;
    GameObject stompIndicator;
    float darkShotTimer = 0f;
    float spinTimer = 0f;
    GameObject spinIndicator;
    int comboIndex = 0;
    bool isComboAttacking = false;
    bool isPhaseChanging = false;
    Vector3 jumpTargetPos;
    bool isLocked = false;
    bool isRightHandBroken = false;
    Collider myCollider;
    GameObject sandstormInstance;
    float tornadoTimer = 0f;
    bool isSlashFinished = false;
    bool isStompStopped = false;
    int activeExplosions = 0;
    bool isThrowFinished = false;
    int activeProjectiles = 0;
    float throwTimer = 0f;
    float triTimer = 0f;
    List<Vector3> poisonZones = new List<Vector3>();
    HashSet<Actor> hitActors = new HashSet<Actor>();
    Vector3 finalAttackDir;
    bool hasUsedCharge80 = false;
    bool hasUsedCharge60 = false;
    bool hasUsedJump70 = false;
    bool hasUsedJump50 = false;
    float lineTimer = 0f;
    bool isInsideBigCircle;
    bool isInsideSafeCircle;
    bool isUsingSkill = false;
    float enhancedChargeTimer = 0f;
    bool hasUsedEnhancedCharge30 = false;
    bool hasUsedEnhancedCharge20 = false;
    bool hasUsedLine25 = false;
    bool hasUsedLine10 = false;
    int phase1ChargeCount = 0;
    bool isBreaking = false;
    Coroutine stunRoutineCoroutine;
    float comboAttackTimer = 0f;
    private bool fireExplosionSoundPlayed;
    private bool poisonExplosionSoundPlayed;

    int[] pattern = new int[] { 3, 4, 3, 4 };
    int patternIndex = 0;
    enum ThrowType
    {
        Fire,
        Poison
    }

    ThrowType currentThrowType;
    protected override void Awake()
    {
        base.Awake();
        myCollider = GetComponent<Collider>();

        slashIndicator = Instantiate(slashIndicatorPrefab, transform);
        slashIndicator.SetActive(false);

        jumpIndicator = Instantiate(jumpIndicatorPrefab);
        jumpIndicator.SetActive(false);

        chargeIndicator = Instantiate(chargeIndicatorPrefab, transform);
        chargeIndicator.SetActive(false);

        spinIndicator = Instantiate(spinIndicatorPrefab, transform);
        spinIndicator.SetActive(false);

        stompIndicator = Instantiate(stompIndicatorPrefab, transform);
        stompIndicator.SetActive(false);
    }

    protected override void Update()
    {
        attackTimer -= Time.deltaTime;
        slashTimer -= Time.deltaTime;
        jumpTimer -= Time.deltaTime;
        chargeTimer -= Time.deltaTime;
        spinTimer -= Time.deltaTime;
        darkShotTimer -= Time.deltaTime;
        stompTimer -= Time.deltaTime;
        tornadoTimer -= Time.deltaTime;
        slamExplosionTimer -= Time.deltaTime;
        throwTimer -= Time.deltaTime;
        triTimer -= Time.deltaTime;
        lineTimer -= Time.deltaTime;
        enhancedChargeTimer -= Time.deltaTime;
        comboAttackTimer -= Time.deltaTime;

        if (_isDead) return;

        UpdatePhase();

        if (attackTimer > 0f || isPhaseChanging || isComboAttacking)
        {
            agent.isStopped = true;

            animator.SetBool("Run_P1", false);
            animator.SetBool("Run_P2", false);

            return;
        }

        if (isStuned)
        {
            agent.isStopped = true;
            return;
        }

        base.Update();
        UpdateIdleState();
    }

    void UpdateIdleState()
    {
        if (agent == null) return;
        if (isAttacking || isPhaseChanging) return;

        bool isMoving = !agent.isStopped && agent.velocity.magnitude > 0.1f;

        if (!isMoving)
        {
            animator.SetBool("Run_P1", false);
            animator.SetBool("Run_P2", false);

            if (currentPhase == BossPhase.Phase1)
            {
                animator.SetBool("Phase1Idle", true);
                animator.SetBool("Phase2Idle", false);
            }
            else
            {
                animator.SetBool("Phase1Idle", false);
                animator.SetBool("Phase2Idle", true);
            }
        }
        else
        {
            animator.SetBool("Phase1Idle", false);
            animator.SetBool("Phase2Idle", false);

            if (currentPhase == BossPhase.Phase1)
            {
                animator.SetBool("Run_P1", true);
                animator.SetBool("Run_P2", false);
            }
            else
            {
                animator.SetBool("Run_P1", false);
                animator.SetBool("Run_P2", true);
            }
        }
    }

    //페이즈 업데이트
    void UpdatePhase()
    {
        if (isPhaseChanging) return;

        float hpPercent = (float)_currentHP / _maxHP;

        if (currentPhase == BossPhase.Phase1
            && hpPercent <= phase2HpPercent
            && !isAttacking
            && !isComboAttacking)
        {
            StartCoroutine(ChangeToPhase2());
        }
    }

    //페이즈2변환
    IEnumerator ChangeToPhase2()
    {
        isPhaseChanging = true;
        isAttacking = true;
        agent.isStopped = true;

        slashIndicator.SetActive(false);
        jumpIndicator.SetActive(false);
        chargeIndicator.SetActive(false);
        spinIndicator.SetActive(false);

        animator.ResetTrigger("AttackReady_P1");
        animator.ResetTrigger("Attack1_P1");
        animator.ResetTrigger("Attack2_P1");
        animator.ResetTrigger("Attack3_P1");
        animator.SetTrigger("PhaseRoar");

        yield return StartCoroutine(IdleDelayRoutine(RoarDelay));

        currentPhase = BossPhase.Phase2;

        slashTimer = 0f;
        jumpTimer = 0f;


        attackTimer = 0f;

        isAttacking = false;
        isPhaseChanging = false;
        isComboAttacking = false;

        agent.isStopped = false;
    }

    //공격시도 (스킬 포함)
    protected override void TryAttack()
    {
        if (attackTimer > 0f || isAttacking) return;
        if (isUsingSkill) return;
        if (isPhaseChanging || isComboAttacking || isStuned) return;
        if (currentTarget == null) return;
        if (!hasStartedCombat)
        {
            hasStartedCombat = true;

            animator.SetTrigger("FirstRoar");

            attackTimer = 2f;
            return;
        }

        float dist = Vector3.Distance(transform.position, currentTarget.position);
        if (currentPhase == BossPhase.Phase1)
        {
            List<System.Action> patterns = new List<System.Action>();

            float hpPercent = (float)_currentHP / _maxHP;

            if (jumpTimer <= 0f)
            {
                if (!hasUsedJump70 && hpPercent <= 0.7f)
                {
                    hasUsedJump70 = true;
                    StartCoroutine(JumpAttack());
                    return;
                }
                else if (!hasUsedJump50 && hpPercent <= 0.5f)
                {
                    hasUsedJump50 = true;
                    StartCoroutine(JumpAttack());
                    return;
                }
            }

            if (chargeTimer <= 0f)
            {
                if (!hasUsedCharge80 && hpPercent <= 0.8f)
                {
                    hasUsedCharge80 = true;
                    StartCoroutine(Charge());
                    return;
                }
                else if (!hasUsedCharge60 && hpPercent <= 0.6f)
                {
                    hasUsedCharge60 = true;
                    StartCoroutine(Charge());
                    return;
                }
            }

            if (slashTimer <= 0f && dist <= slashRange)
                patterns.Add(() => StartCoroutine(Slash()));

            if (tornadoTimer <= 0f)
                patterns.Add(() => StartCoroutine(TornadoSkill()));

            if (throwTimer <= 0f)
                patterns.Add(() => StartCoroutine(ThrowPattern()));

            if (comboAttackTimer <= 0f)
                patterns.Add(() => StartCoroutine(DoubleComboAttack()));

            patterns.Add(() => base.TryAttack());

            if (patterns.Count == 0) return;

            int index = Random.Range(0, patterns.Count);
            patterns[index].Invoke();

            return;
        }

        if (currentPhase == BossPhase.Phase2)
        {
            List<System.Action> patterns = new List<System.Action>();

            float hpPercent = (float)_currentHP / _maxHP;

            if (enhancedChargeTimer <= 0f)
            {
                if (!hasUsedEnhancedCharge30 && hpPercent <= 0.30f)
                {
                    hasUsedEnhancedCharge30 = true;
                    StartCoroutine(EnhancedCharge());
                    return;
                }
                else if (!hasUsedEnhancedCharge20 && hpPercent <= 0.20f)
                {
                    hasUsedEnhancedCharge20 = true;
                    StartCoroutine(EnhancedCharge());
                    return;
                }
            }

            if (lineTimer <= 0f)
            {
                if (!hasUsedLine25 && hpPercent <= 0.25f)
                {
                    hasUsedLine25 = true;
                    StartCoroutine(LinePatternAttack());
                    return;
                }
                else if (!hasUsedLine10 && hpPercent <= 0.10f)
                {
                    hasUsedLine10 = true;
                    StartCoroutine(LinePatternAttack());
                    return;
                }
            }

            if (spinTimer <= 0f)
            {
                patterns.Add(() => StartCoroutine(SpinAttack()));
                patterns.Add(() => StartCoroutine(SpinAttack()));
            }

            if (darkShotTimer <= 0f && dist >= darkShotMinDistance)
            {
                patterns.Add(() => StartCoroutine(DarkShot()));
                patterns.Add(() => StartCoroutine(DarkShot()));
            }

            if (stompTimer <= 0f)
            {
                patterns.Add(() => StartCoroutine(StompAttack())); // 1칸만 -> 다른 스킬들보다 덜 나오게
            }

            if (slamExplosionTimer <= 0f)
            {
                patterns.Add(() => StartCoroutine(SlamExplosionPattern()));
                patterns.Add(() => StartCoroutine(SlamExplosionPattern()));
            }

            if (triTimer <= 0f)
            {
                patterns.Add(() => StartCoroutine(SmashCombo()));
                patterns.Add(() => StartCoroutine(SmashCombo()));
            }

            patterns.Add(() => base.TryAttack());
            patterns.Add(() => base.TryAttack());

            if (patterns.Count == 0) return;

            int index = Random.Range(0, patterns.Count);
            patterns[index].Invoke();
            return;
        }

        base.TryAttack();
    }

    //공격
    protected override void Attack()
    {
        if (isComboAttacking) return;

        StartCoroutine(ComboAttack());
    }
    //기본 콤보
    IEnumerator ComboAttack()
    {
        if (isUsingSkill) yield break;
        isUsingSkill = true;
        if (isPhaseChanging) yield break;

        isAttacking = true;
        isComboAttacking = true;

        agent.isStopped = true;
        agent.updateRotation = false;

        agent.velocity = Vector3.zero;
        agent.ResetPath();

        Vector3 dir = currentTarget.position - transform.position;
        dir.y = 0;

        float rotateTime = 0.3f;
        float t = 0f;

        Quaternion startRot = transform.rotation;
        Quaternion targetRot = Quaternion.LookRotation(dir);

        while (t < rotateTime)
        {
            t += Time.deltaTime;
            transform.rotation = Quaternion.Slerp(startRot, targetRot, t / rotateTime);
            yield return null;
        }

        attackDirection = dir.normalized;

        if (currentPhase == BossPhase.Phase1)
            animator.SetTrigger("AttackReady_P1");
        else
            animator.SetTrigger("AttackReady_P2");

        yield return new WaitForSeconds(1.5f);

        int rand = Random.Range(1, 4);

        if (currentPhase == BossPhase.Phase1)
            animator.SetTrigger($"Attack{rand}_P1");
        else
            animator.SetTrigger($"Attack{rand}_P2");

        yield return StartCoroutine(IdleDelayRoutine(normalDelay));

        agent.updateRotation = true;
        agent.isStopped = false;

        isComboAttacking = false;
        EndAttack();
        isUsingSkill = false;
        attackTimer = attackCooldown;
    }

    //2단 콤보 
    IEnumerator DoubleComboAttack()
    {
        if (isUsingSkill) yield break;
        isUsingSkill = true;

        if (isPhaseChanging || _isDead)
        {
            isUsingSkill = false;
            yield break;
        }

        isAttacking = true;
        isComboAttacking = true;

        agent.isStopped = true;
        agent.updateRotation = false;
        agent.velocity = Vector3.zero;

        Tg.Combo(EffectLookMeasured.WolfComboStompHit, attackRange);   // 범위 표시(EffectLook 3c)
        EffectFit.Arm(FitAttack.WolfCombo1);   // 이펙트 크기(EffectLook 5b): 다음 위에서 아래로 할퀴기 이펙트는 이 콤보 부채꼴에 맞춤
        yield return StartCoroutine(RotateLikeSlash(0.4f));
        attackDirection = transform.forward;
        animator.SetTrigger("ComboStomp");

        yield return new WaitForSeconds(0.8f);

        Tg.Combo(EffectLookMeasured.WolfComboClawHit, attackRange);   // 범위 표시(EffectLook 3c)
        EffectFit.Arm(FitAttack.WolfCombo2);   // 이펙트 크기(EffectLook 5b): 다음 할퀴기 이펙트는 이 콤보 부채꼴에 맞춤
        yield return StartCoroutine(RotateLikeSlash(0.4f));
        attackDirection = transform.forward;
        animator.SetTrigger("ComboClaw");


        yield return new WaitForSeconds(1.5f); 
        yield return new WaitForSeconds(twoComboDelay);

        comboAttackTimer = comboAttackCooldown; 
        attackTimer = attackCooldown;

        isComboAttacking = false;
        EndAttack();

        agent.isStopped = false;
        agent.updateRotation = true;

        isUsingSkill = false;
    }

    //불독 스킬 
    IEnumerator ThrowPattern()
    {
        if (isUsingSkill) yield break;
        isUsingSkill = true;

        fireExplosionSoundPlayed = false;
        poisonExplosionSoundPlayed = false;

        if (isPhaseChanging) yield break;

        hitActors.Clear(); 

        isAttacking = true;
        isComboAttacking = true;

        agent.isStopped = true;
        agent.velocity = Vector3.zero;
        agent.updateRotation = false;

        Vector3 dir = currentTarget.position - transform.position;
        dir.y = 0;
        transform.rotation = Quaternion.LookRotation(dir);

        currentThrowType = (Random.value < 0.5f) ? ThrowType.Fire : ThrowType.Poison;

        animator.SetTrigger("Throw");

        yield return new WaitUntil(() => isThrowFinished);
        isThrowFinished = false;

        yield return new WaitUntil(() => activeProjectiles <= 0);

        if (currentThrowType == ThrowType.Poison)
        {
            ApplyPoisonDamage();
            poisonZones.Clear();
        }

        yield return new WaitForSeconds(throwDelay);

        throwTimer = throwCooldown;

        isComboAttacking = false;

        EndAttack();
        isUsingSkill = false;
        agent.isStopped = false;
        agent.updateRotation = true;
    }

    //불독 장판 스폰
    void SpawnThrowProjectiles()
    {
        int count = 7;
        activeProjectiles = count;

        for (int i = 0; i < count; i++)
        {
            Vector3 targetPos = GetRandomPointAroundPlayer(throwRadius);

            GameObject prefab = (currentThrowType == ThrowType.Fire)
                ? fireballPrefab
                : poisonBallPrefab;

            GameObject proj = Instantiate(prefab, throwPoint.position, Quaternion.identity);

            StartCoroutine(MoveProjectile(proj, targetPos));
        }
    }

    //플레이어 주변 던지기
    Vector3 GetRandomPointAroundPlayer(float radius)
    {
        float angle = Random.Range(0f, 360f);
        float dist = Random.Range(1f, radius);

        Vector3 dir = Quaternion.Euler(0, angle, 0) * Vector3.forward;

        Vector3 pos = currentTarget.position + dir * dist;
        pos.y = 0.05f;

        return pos;
    }

    IEnumerator MoveProjectile(GameObject proj, Vector3 targetPos)
    {
        Vector3 start = proj.transform.position;

        float time = 0f;
        float duration = 0.7f;

        while (time < duration)
        {
            time += Time.deltaTime;
            float t = time / duration;

            Vector3 pos = Vector3.Lerp(start, targetPos, t);
            pos.y += Mathf.Sin(t * Mathf.PI) * 3f;

            proj.transform.position = pos;

            yield return null;
        }

        Destroy(proj);

        SpawnExplosionPattern(targetPos);
    }
    void SpawnExplosionPattern(Vector3 pos)
    {
        if (currentThrowType == ThrowType.Fire)
        {
            StartCoroutine(FireExplosion(pos));
        }
        else
        {
            StartCoroutine(PoisonExplosion(pos));
        }
    }

    //불 장판 
    IEnumerator FireExplosion(Vector3 pos)
    {
        float radius = 4f;

        GameObject indicator = Instantiate(
            throwIndicatorPrefab,
            pos,
            Quaternion.Euler(-90f, 0f, 0f)
        );

        indicator.transform.localScale = Vector3.zero;

        SetIndicatorColor(indicator, Color.red);

        StartCoroutine(
            GrowIndicator(indicator, radius, throwWarningTime)
        );

        yield return new WaitForSeconds(throwWarningTime);

        if (indicator != null)
            Destroy(indicator, EffectLookRules.FlashTime);   // 범위 표시 통일: 번쩍이 보이게

        // 추가
        if (!fireExplosionSoundPlayed)
        {
            fireExplosionSoundPlayed = true;
            PlayFireballExplosionSound();
        }

        SpawnFireFieldVFX(pos, radius);   // 이펙트 크기(EffectLook 5b): 불 장판 원(radius)에 맞춤 — 조절 창 미리 보기도 같은 함수

        Collider[] hits = Physics.OverlapSphere(
            pos,
            radius,
            targetLayer
        );

        foreach (var hit in hits)
        {
            Actor actor = hit.GetComponent<Actor>();

            if (actor == null || actor.IsDead)
                continue;

            if (hitActors.Contains(actor))
                continue;

            hitActors.Add(actor);

            actor.TakeDamage(fireDamage, 1f);
        }

        activeProjectiles--;
    }

    //독 장판
    IEnumerator PoisonExplosion(Vector3 pos)
    {
        poisonZones.Add(pos);

        // 범위 표시 통일(EffectLook E4): 도넛 하나 — 바깥 poisonOuterRadius, 안전 구멍 반지름 4(판정 safeRadius 와 같음)
        GameObject bigIndicator = Instantiate(throwIndicatorPrefab, pos + Vector3.up * 0.01f, Quaternion.identity);
        bigIndicator.GetComponent<Telegraph>().Configure(EffectLookRules.Shape.Circle, 0.5f, 0f, EffectLookRules.HoleRatio(poisonOuterRadius, 4f));
        StartCoroutine(GrowIndicator(bigIndicator, poisonOuterRadius, throwWarningTime));
        Destroy(bigIndicator, throwWarningTime + EffectLookRules.FlashTime);

        yield return new WaitForSeconds(throwWarningTime);

        // 추가
        if (!poisonExplosionSoundPlayed)
        {
            poisonExplosionSoundPlayed = true;
            PlayPoisonExplosionSound();
        }

        int vfxCount = 15;

        for (int i = 0; i < vfxCount; i++)
        {
            Vector3 randomPos = GetRandomPointInDonut(
                pos,
                4f,
                poisonOuterRadius
            );

            GameObject vfx = Instantiate(
                poisonVFX,
                randomPos,
                Quaternion.identity
            );

            Destroy(vfx, 2f);
        }

        activeProjectiles--;
    }

    Vector3 GetRandomPointInDonut(Vector3 center, float innerRadius, float outerRadius)
    {
        float angle = Random.Range(0f, 360f);
        float dist = Random.Range(innerRadius, outerRadius);

        Vector3 dir = Quaternion.Euler(0, angle, 0) * Vector3.forward;
        Vector3 pos = center + dir * dist;

        pos.y = 0.05f;

        return pos;
    }

    //독 장판 데미지 주기
    void ApplyPoisonDamage()
    {
        float safeRadius = 4f;

        foreach (var zone in poisonZones)
        {
            Collider[] hits = Physics.OverlapSphere(zone, poisonOuterRadius, targetLayer);

            foreach (var hit in hits)
            {
                Actor actor = hit.GetComponent<Actor>();
                if (actor == null || actor.IsDead) continue;

                bool isInsideSafeCircle = false;

                foreach (var safeZone in poisonZones)
                {
                    float safeDist = Vector3.Distance(actor.transform.position, safeZone);

                    if (safeDist <= safeRadius)
                    {
                        isInsideSafeCircle = true;
                        break;
                    }
                }

                if (!isInsideSafeCircle)
                {
                    if (hitActors.Contains(actor)) continue;

                    hitActors.Add(actor);
                    actor.TakeDamage(poisonDamage, 1f);
                }
            }
        }
    }

    //장판 색 바꾸기
    void SetIndicatorColor(GameObject indicator, Color color)
    {
        // 범위 표시 통일(EffectLook E4): 모든 예고는 맵 진홍 하나 — 색을 따로 바꾸지 않음(독 초록·흰 안전 원은 도넛으로 바뀜)
    }

    // 범위 표시 통일(EffectLook E10): 돌진 폭 = 몸통(충돌 상자) 폭
    float ChargeIndicatorWidth()
    {
        if (myCollider == null) return 4f;
        Vector3 b = myCollider.bounds.size;
        return Mathf.Max(b.x, b.z);
    }
    //장판 자라나는 코드
    IEnumerator GrowIndicator(GameObject indicator, float radius, float duration)
    {
        // 범위 표시 통일(EffectLook E10): 처음부터 전체 크기(지름 radius × 2) + duration 동안 안쪽이 차오름(옛: 0 → 지름으로 커짐)
        var tg = indicator != null ? indicator.GetComponent<Telegraph>() : null;
        if (tg == null) yield break;
        tg.SetWorldSize(radius * 2f, radius * 2f);
        tg.Play(duration);
    }

    //오른쪽 할퀴기
    IEnumerator Slash()
    {
        if (isUsingSkill) yield break;
        isUsingSkill = true;
        if (isPhaseChanging) yield break;

        isAttacking = true;
        isComboAttacking = true;

        agent.isStopped = true;
        agent.velocity = Vector3.zero;
        agent.updateRotation = false;

        float speedMul = isRightHandBroken ? brokenHandAttackSpeedMultiplier : 1f;
        float animSpeed = isRightHandBroken ? brokenHandAnimSpeed : 1f;

        animator.speed = animSpeed;

        float rotateTime = 0.5f / speedMul;
        float timer = 0f;

        while (timer < rotateTime)
        {
            if (isPhaseChanging)
            {
                ResetAnimSpeed();
                EndAttack();
                yield break;
            }

            timer += Time.deltaTime;

            if (currentTarget != null)
            {
                Vector3 dir = currentTarget.position - transform.position;
                dir.y = 0;

                if (dir.sqrMagnitude > 0.01f)
                {
                    Quaternion targetRot = Quaternion.LookRotation(dir);
                    transform.rotation = Quaternion.Slerp(
                        transform.rotation,
                        targetRot,
                        Time.deltaTime * 5f
                    );

                    attackDirection = dir.normalized;
                }
            }

            yield return null;
        }

        if (currentTarget != null)
        {
            Vector3 dir = currentTarget.position - transform.position;
            dir.y = 0;
            attackDirection = dir.normalized;
        }

        ShowSlashIndicator();

        yield return new WaitForSeconds(1.5f / speedMul);

        // 범위 표시 통일(EffectLook E10): 끄지 않음 — 판정(0.3초 뒤)까지 차오른 뒤 번쩍하고 스스로 사라짐

        animator.SetTrigger("Slash");

        yield return new WaitForSeconds(0.3f / speedMul);

        DealSlashDamage();

        yield return new WaitForSeconds(slashDelay / speedMul);

        slashTimer = slashCooldown;

        isComboAttacking = false;

        ResetAnimSpeed();

        EndAttack();
        isUsingSkill = false;
        agent.isStopped = false;
        agent.updateRotation = true;
    }
    //할퀴기 범위장판
    void ShowSlashIndicator()
    {
        // 범위 표시 통일(EffectLook E10): 실제 판정과 같은 부채꼴 — 보스 위치에서 각도 slashAngle,
        // 반지름 = 판정 구의 먼 끝(중심 slashRange/2 + 반지름 slashRange). 판정까지 (1.5 + 0.3) ÷ 속도 배율 초 동안 차오름
        float speedMul = isRightHandBroken ? brokenHandAttackSpeedMultiplier : 1f;
        slashIndicator.transform.SetPositionAndRotation(transform.position, Quaternion.LookRotation(attackDirection));
        var tg = slashIndicator.GetComponent<Telegraph>();
        tg.Configure(EffectLookRules.Shape.Sector, 1f, EffectLookRules.SectorHalfAngle(slashAngle), 0f);
        tg.SetWorldSize(slashRange * 1.5f, slashRange * 1.5f);
        tg.Play((1.5f + 0.3f) / speedMul);
    }
    //할퀴기 데미지
    void DealSlashDamage()
    {
        Vector3 center = transform.position + attackDirection * (slashRange * 0.5f);

        Collider[] hits = Physics.OverlapSphere(
            center,
            slashRange,
            targetLayer
        );

        foreach (var hit in hits)
        {
            Actor actor = hit.GetComponent<Actor>();
            if (actor == null || actor == this) continue;

            Vector3 toTarget = (actor.transform.position - transform.position).normalized;

            float dot = Vector3.Dot(attackDirection, toTarget);

            float cos = Mathf.Cos(slashAngle * 0.5f * Mathf.Deg2Rad);

            if (dot >= cos)
            {
                actor.TakeDamage(slashDamage, 1f);
            }
        }
    }
    //점프 어택
    IEnumerator JumpAttack()
    {
        if (isUsingSkill) yield break;
        isUsingSkill = true;
        if (isPhaseChanging) yield break;

        isLocked = false;
        isAttacking = true;
        isComboAttacking = true;
        isInvincible = true;

        myCollider.enabled = false;

        agent.isStopped = true;
        agent.updateRotation = false;

        animator.SetTrigger("Jump");

        yield return new WaitForSeconds(0.3f);

        ShowJumpIndicator();

        float followSpeed = 2.0f;
        float keepDistance = 2.5f;

        float upTime = 0.6f;
        float airTime = jumpDelay;
        float downTime = 0.5f;
        float jumpHeight = 7f;

        Vector3 startPos = transform.position;
        float timer = 0f;

        while (timer < upTime)
        {
            if (isPhaseChanging || _isDead)
            {
                EndAttack();
                yield break;
            }

            timer += Time.deltaTime;

            float t = timer / upTime;
            t = Mathf.SmoothStep(0, 1, t);

            Vector3 pos = transform.position;

            if (currentTarget != null)
            {
                Vector3 targetPos = currentTarget.position;

                Vector3 dir = targetPos - pos;
                dir.y = 0;

                if (dir.magnitude > keepDistance)
                    pos += dir.normalized * followSpeed * Time.deltaTime;

                if (dir.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.LookRotation(dir);

                jumpTargetPos = new Vector3(targetPos.x, 0.05f, targetPos.z);
            }

            pos.y = Mathf.Lerp(startPos.y, startPos.y + jumpHeight, t);
            transform.position = pos;

            jumpIndicator.transform.position = jumpTargetPos;

            yield return null;
        }

        HideModel();
        animator.speed = 0f;

        timer = 0f;

        while (timer < airTime)
        {
            if (isPhaseChanging || _isDead)
            {
                EndAttack();
                yield break;
            }

            timer += Time.deltaTime;

            float t = timer / airTime;

            Vector3 pos = transform.position;

            if (currentTarget != null && !isLocked)
            {
                Vector3 targetPos = currentTarget.position;

                Vector3 dir = targetPos - pos;
                dir.y = 0;

                if (dir.magnitude > keepDistance)
                    pos += dir.normalized * followSpeed * Time.deltaTime;

                jumpTargetPos = new Vector3(targetPos.x, 0.05f, targetPos.z);
            }

            if (!isLocked && t >= 0.8f)
            {
                isLocked = true;
            }

            transform.position = pos;
            jumpIndicator.transform.position = jumpTargetPos;

            yield return null;
        }

        transform.position = new Vector3(
            jumpTargetPos.x,
            transform.position.y,
            jumpTargetPos.z
        );

        jumpIndicator.GetComponent<Telegraph>().Finish();   // 범위 표시 통일: 끄는 대신 번쩍 후 스스로 사라짐

        yield return new WaitForSeconds(1f);

        ShowModel();
        animator.speed = 1.4f;
        timer = 0f;

        float startY = startPos.y + jumpHeight;

        while (timer < downTime)
        {
            if (isPhaseChanging || _isDead)
            {
                myCollider.enabled = true;
                EndAttack();
                yield break;
            }

            timer += Time.deltaTime;

            float t = timer / downTime;

            float curve = t * t;

            Vector3 pos = transform.position;
            pos.y = Mathf.Lerp(startY, startPos.y, curve);

            transform.position = pos;

            jumpIndicator.transform.position = jumpTargetPos;

            yield return null;
        }

        yield return new WaitForSeconds(0.05f);
        myCollider.enabled = true;
        OnJumpImpact();

        isInvincible = false;

        yield return new WaitForSeconds(jump2Delay);

        jumpTimer = jumpCooldown;

        isComboAttacking = false;
        EndAttack();
        isUsingSkill = false;
        attackTimer = attackCooldown;

        agent.isStopped = false;
        agent.updateRotation = true;
    }
    //점프어택 장판
    void ShowJumpIndicator()
    {
        // 범위 표시 통일(EffectLook E10): 판정 반지름(jumpAttackRange) 원 — 공중에서 대상을 따라가며 (오르기 0.6 + jumpDelay) 초 동안 차오름
        if (currentTarget != null)
            jumpTargetPos = new Vector3(currentTarget.position.x, 0.05f, currentTarget.position.z);
        jumpIndicator.transform.SetPositionAndRotation(jumpTargetPos, Quaternion.identity);
        var tg = jumpIndicator.GetComponent<Telegraph>();
        tg.SetWorldSize(jumpAttackRange * 2f, jumpAttackRange * 2f);
        tg.Play(0.6f + jumpDelay);
    }
    public void HideModel()
    { modelRoot.SetActive(false); }
    public void ShowModel()
    { modelRoot.SetActive(true); }
    //돌진 
    IEnumerator Charge()
    {
        if (isUsingSkill) yield break;
        isUsingSkill = true;
        if (isPhaseChanging)
        {
            isUsingSkill = false;
            yield break;
        }
        isAttacking = true;
        isComboAttacking = true;
        isCharging = true;

        phase1ChargeCount++;

        float currentChargeSpeed = chargeSpeed;

        // 2번째 돌진이고, 1번째 돌진 때 부위가 이미 부서졌다면 느리게
        if (phase1ChargeCount == 2 && isRightHandBroken)
        {
            currentChargeSpeed = secondChargeBrokenSpeed;
        }

        agent.isStopped = true;
        agent.updateRotation = false;
        agent.velocity = Vector3.zero;
        agent.ResetPath();

        animator.SetTrigger("ChargeReady");

        chargeIndicator.GetComponent<Telegraph>().Play(chargeLockTime);   // 범위 표시 통일: 고정 시간 동안 차오름

        float timer = 0f;

        while (timer < chargeLockTime)
        {
            if (isPhaseChanging || _isDead)
            {
                chargeIndicator.SetActive(false);
                EndAttack();
                isUsingSkill = false;
                yield break;
            }

            timer += Time.deltaTime;

            if (currentTarget != null)
            {
                Vector3 dir = currentTarget.position - transform.position;
                dir.y = 0;

                if (dir.sqrMagnitude > 0.01f)
                {
                    Quaternion targetRot = Quaternion.LookRotation(dir);

                    transform.rotation = Quaternion.Slerp(
                        transform.rotation,
                        targetRot,
                        Time.deltaTime * 6f
                    );

                    // 범위 표시 통일(EffectLook E10): 보스 위치에서 앞으로 길이 chargeDistance, 폭 = 몸통 폭
                    chargeIndicator.transform.SetPositionAndRotation(transform.position, Quaternion.LookRotation(transform.forward));
                    chargeIndicator.GetComponent<Telegraph>().SetWorldSize(ChargeIndicatorWidth(), chargeDistance);
                }
            }

            yield return null;
        }
        Vector3 finalDir = transform.forward;
        attackDirection = finalDir;

        chargeIndicator.GetComponent<Telegraph>().Finish();   // 범위 표시 통일: 끄는 대신 번쩍 후 스스로 사라짐

        yield return new WaitForSeconds(chargeStartDelay);
        PlayWolfDashSound();
        animator.SetTrigger("Charge");

        yield return new WaitForSeconds(0.2f);

        float moved = 0f;
        bool hasHit = false;

        while (moved < chargeDistance)
        {
            float step = currentChargeSpeed * Time.deltaTime;

            if (Physics.BoxCast(
                transform.position + Vector3.up * 1f,
                new Vector3(1.2f, 1f, 1.2f),
                finalDir,
                out RaycastHit wallHit,
                transform.rotation,
                step + 0.3f,
                wallLayer
            ))
            {
                // 벽 앞에서 멈춤
                transform.position = wallHit.point - finalDir * 1.2f;
                break;
            }

            transform.position += finalDir * step;
            moved += step;

            if (!hasHit)
            {
                Collider[] hits = Physics.OverlapSphere(
                    transform.position,
                    1.5f,
                    targetLayer
                );

                foreach (var hit in hits)
                {
                    Actor actor = hit.GetComponent<Actor>();
                    if (actor == null || actor == this) continue;

                    actor.TakeDamage(25, 1f);
                    hasHit = true;
                    break;
                }
            }

            Collider[] envHits = Physics.OverlapSphere(
                transform.position,
                1.2f,
                LayerMask.GetMask("Environment")
            );

            if (envHits.Length > 0)
            {
                isCharging = false;
                isComboAttacking = false;

                EndAttack();

                foreach (var hit in envHits)
                {
                    FractureThis f = hit.GetComponentInParent<FractureThis>();

                    if (f != null && f.gameObject.activeSelf)
                    {
                        f.FractureAndDestroy();

                        if (f.gameObject != hit.gameObject)
                        {
                            hit.gameObject.SetActive(false);
                        }

                        break;
                    }
                }

                float currentStun = (phase1ChargeCount == 1) ? firstChargeStunDuration : secondChargeStunDuration;

                stunRoutineCoroutine = StartCoroutine(StunRoutine(currentStun));
                isUsingSkill = false;
                yield break;
            } 

            yield return null;
        }

        yield return new WaitForSeconds(chargeDelay);

        chargeTimer = chargeCooldown;

        isCharging = false;
        isComboAttacking = false;
        EndAttack();
        isUsingSkill = false;
        agent.isStopped = false;
        agent.updateRotation = true;
    }
    //스턴
    IEnumerator StunRoutine(float duration)
    {
        isStuned = true;
        isAttacking = true;
        isComboAttacking = false;

        agent.isStopped = true;
        agent.velocity = Vector3.zero;
        agent.updateRotation = false;

        animator.SetBool("Stun", true);

        RightHandPointCollider.SetActive(true);

        WeakPoint wp = RightHandPointCollider.GetComponent<WeakPoint>();
        wp.Init(RightHandPointHP, this);

        yield return new WaitForSeconds(duration);

        if (isBreaking) yield break;

        RightHandPointCollider.SetActive(false);

        animator.SetBool("Stun", false);

        isStuned = false;
        isAttacking = false;
        isComboAttacking = false;

        EndAttack();
        agent.isStopped = false;
        agent.updateRotation = true;

        attackTimer = 2f;
        stunRoutineCoroutine = null;
    }

    //스턴 후 부위파괴
    public void OnWeakPointBreak()
    {
        if (isRightHandBroken || _isDead) return;

        isRightHandBroken = true;
        isBreaking = true;

        if (stunRoutineCoroutine != null)
        {
            StopCoroutine(stunRoutineCoroutine);
            stunRoutineCoroutine = null;
        }

        animator.SetBool("Stun", false);

        StartCoroutine(BreakRoutine());
    }

    //스턴 후 부위파괴
    IEnumerator BreakRoutine()
    {
        attackTimer = 999f;
        isStuned = false;
        isAttacking = true;
        isComboAttacking = false;

        RightHandPointCollider.SetActive(false);

        agent.isStopped = true;
        agent.velocity = Vector3.zero;
        agent.updateRotation = false;

        animator.speed = 0.23f;
        animator.SetTrigger("Break");

        yield return new WaitForSecondsRealtime(breakAnimTime);

        animator.speed = 0f;

        yield return new WaitForSecondsRealtime(breakDownTime);

        animator.speed = 0.5f;
        animator.SetTrigger("GetUp");

        yield return new WaitForSecondsRealtime(getUpTime);

        attackTimer = 4f;
        animator.speed = 1f;
        isAttacking = false;
        isBreaking = false;

        EndAttack();
        agent.isStopped = false;
        agent.updateRotation = true;
    }

    //점프 데미지 주기
    void DealJumpDamage()
    {
        Collider[] hits = Physics.OverlapSphere(
            transform.position,
            jumpAttackRange,
            targetLayer
        );

        foreach (var hit in hits)
        {
            Actor actor = hit.GetComponent<Actor>();

            if (actor == null || actor == this) continue;

            actor.TakeDamage(jumpAttackDamage, 1f);
        }
    }

    //회오리 스킬
    IEnumerator TornadoSkill()
    {
        if (isUsingSkill) yield break;
        isUsingSkill = true;
        if (isPhaseChanging) yield break;

        isAttacking = true;
        isComboAttacking = true;

        agent.isStopped = true;
        agent.updateRotation = false;

        animator.SetTrigger("Tornado");
        Tg.Tornado(tornadoDuration);   // 범위 표시(EffectLook 3c)

        float timer = 0f;

        yield return new WaitUntil(() => tornadoVFX.activeSelf);

        while (timer < tornadoDuration)
        {
            timer += Time.deltaTime;

            if (currentTarget != null)
            {
                Vector3 dir = currentTarget.position - transform.position;
                dir.y = 0;

                if (dir.sqrMagnitude > 0.01f)
                {
                    transform.position += dir.normalized * tornadoSpeed * Time.deltaTime;
                    transform.rotation = Quaternion.LookRotation(dir);
                }

                ApplyTornadoPull(currentTarget);
            }

            yield return null;
        }

        EndTornado();

        yield return new WaitForSeconds(0.5f);
        yield return new WaitForSeconds(tornadoDelay);

        isComboAttacking = false;
        EndAttack();

        tornadoTimer = tornadoCooldown;
        isUsingSkill = false;
        agent.isStopped = false;
        agent.updateRotation = true;
    }

    public void OnTornadoTransform()
    {
        Tg.TornadoStart();   // 범위 표시(EffectLook 3c)
        animator.speed = 0f;

        HideModel();
        myCollider.enabled = false;

        tornadoVFX.SetActive(true);

        tornadoVFX.transform.position = transform.position;
        tornadoVFX.transform.localPosition = Vector3.zero;

        var ps = tornadoVFX.GetComponent<ParticleSystem>();
        if (ps != null) ps.Play();

        sandstormInstance = Instantiate(
            sandstormVFXPrefab,
            transform.position,
            Quaternion.identity
        );
        SoundManager.Instance.PlaySound("Tornado");
    }

    void EndTornado()
    {
        Tg.TornadoEnd();   // 범위 표시(EffectLook 3c)
        tornadoVFX.SetActive(false);

        SoundManager.Instance.StopSound("Tornado");

        if (sandstormInstance != null)
            Destroy(sandstormInstance);

        ShowModel();
        myCollider.enabled = true;

        animator.speed = 1f;
    }

    //토네이도 플레이어 당기는 힘
    void ApplyTornadoPull(Transform target)
    {
        Actor actor = target.GetComponent<Actor>();

        if (actor == null || actor.IsDead) return;

        float dist = Vector3.Distance(transform.position, target.position);

        if (dist > tornadoPullRadius) return;

        Vector3 dir = (transform.position - target.position).normalized;

        float force = tornadoPullForce * (1f - (dist / tornadoPullRadius));

        if (dist < tornadoMinDistance)
            force *= 0.3f;

        Rigidbody rb = target.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.AddForce(dir * force, ForceMode.Acceleration);
        }
        else
        {
            target.position += dir * force * Time.deltaTime;
        }
    }
    //휘두르기
    IEnumerator SpinAttack()
    {
        if (isUsingSkill) yield break;
        isUsingSkill = true;
        if (isPhaseChanging) yield break;
        isAttacking = true;
        isComboAttacking = true;

        agent.isStopped = true;
        agent.velocity = Vector3.zero;
        agent.updateRotation = false;

        ShowSpinIndicator(1.5f);

        yield return new WaitForSeconds(1.5f);

        spinIndicator.GetComponent<Telegraph>().Finish();   // 범위 표시 통일: 번쩍 후 스스로 사라짐

        animator.SetTrigger("Spin");

        yield return new WaitForSeconds(1f);
        yield return new WaitForSeconds(spinDelay);

        spinTimer = spinCooldown;

        isComboAttacking = false;
        EndAttack();
        isUsingSkill = false;
        agent.isStopped = false;
        agent.updateRotation = true;
    }
    //휘두르기 보여주기
    void ShowSpinIndicator(float duration)
    {
        // 범위 표시 통일(EffectLook E10): 판정 반지름(spinAttackRange) 원 — 보스 둘레, duration 초 동안 차오름
        spinIndicator.transform.SetPositionAndRotation(transform.position, Quaternion.identity);
        var tg = spinIndicator.GetComponent<Telegraph>();
        tg.SetWorldSize(spinAttackRange * 2f, spinAttackRange * 2f);
        tg.Play(duration);
        EffectFit.Arm(FitAttack.WolfSpin);   // 이펙트 크기(EffectLook 5b): 다음 휘두르기 이펙트는 이 원에 맞춤(던지기 · 회오리의 같은 이펙트는 옛 크기)
    }
    //휘두르기 데미지 주기
    public void DealSpinDamage()
    {
        Collider[] hits = Physics.OverlapSphere(
            transform.position,
            spinAttackRange,
            targetLayer
        );

        foreach (var hit in hits)
        {
            Actor actor = hit.GetComponent<Actor>();
            if (actor == null || actor == this) continue;

            actor.TakeDamage(spinAttackDamage, 1f);
        }
    }

    //암흑 공 샷
    IEnumerator DarkShot()
    {
        if (isUsingSkill) yield break;
        isUsingSkill = true;
        if (isPhaseChanging) yield break;

        isAttacking = true;
        isComboAttacking = true;

        agent.isStopped = true;
        agent.updateRotation = false;

        Vector3 dir = currentTarget.position - transform.position;
        dir.y = 0;
        dir.Normalize();
        Tg.DarkShot(dir, projectileSpeed, projectileLifeTime, spreadAngle);   // 범위 표시(EffectLook 3c)

        float rotateTime = 0.4f;
        float t = 0f;

        Quaternion startRot = transform.rotation;
        Quaternion targetRot = Quaternion.LookRotation(dir);

        while (t < rotateTime)
        {
            t += Time.deltaTime;
            transform.rotation = Quaternion.Slerp(startRot, targetRot, t / rotateTime);
            yield return null;
        }
        attackDirection = dir;
        animator.SetTrigger("DarkShot");

        yield return new WaitForSeconds(1f);
        yield return new WaitForSeconds(darkDelay);

        darkShotTimer = darkShotCooldown;

        isComboAttacking = false;
        EndAttack();
        isUsingSkill = false;
        agent.isStopped = false;
        agent.updateRotation = true;
    }
    //암흑 공 샷
    void FireSpreadProjectiles(Vector3 forward)
    {
        float halfAngle = spreadAngle * 0.5f;

        GameObject center = SpawnProjectile(forward);

        Vector3 leftDir = Quaternion.Euler(0, -halfAngle, 0) * forward;
        GameObject left = SpawnProjectile(leftDir);

        Vector3 rightDir = Quaternion.Euler(0, halfAngle, 0) * forward;
        GameObject right = SpawnProjectile(rightDir);

        Tg.DarkShotFired(center, left, right);   // 범위 표시(EffectLook 3c): 구슬이 지워지면 띠도 끝
    }
    //암흑 공 샷
    GameObject SpawnProjectile(Vector3 dir)   // 범위 표시(EffectLook 3c): 쏜 구슬을 돌려줌(띠가 구슬을 따라 끝나게)
    {
        GameObject proj = Instantiate(darkProjectilePrefab, firePoint.position, Quaternion.LookRotation(dir));

        Rigidbody rb = proj.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.linearVelocity = dir * projectileSpeed;
        }

        Destroy(proj, projectileLifeTime);
        return proj;
    }

    //내려찍기 공격
    IEnumerator StompAttack()
    {
        if (isUsingSkill) yield break;
        isUsingSkill = true;
        if (isPhaseChanging) yield break;

        isAttacking = true;
        isComboAttacking = true;

        agent.isStopped = true;
        agent.updateRotation = false;

        Vector3 dir = currentTarget.position - transform.position;
        dir.y = 0;

        float rotateTime = 0.3f;
        float t = 0f;

        Quaternion startRot = transform.rotation;
        Quaternion targetRot = Quaternion.LookRotation(dir);

        while (t < rotateTime)
        {
            t += Time.deltaTime;
            transform.rotation = Quaternion.Slerp(startRot, targetRot, t / rotateTime);
            yield return null;
        }

        attackDirection = dir.normalized;

        yield return new WaitForSeconds(stompWarningTime);

        animator.speed = 0.4f;

        animator.SetTrigger("Stomp");

        yield return new WaitForSeconds(3f);
        DoStompDamage();

        yield return new WaitForSeconds(stompDelay);


        stompTimer = stompCooldown;

        isComboAttacking = false;

        attackTimer = attackCooldown;

        EndAttack();
        isUsingSkill = false;
        agent.isStopped = false;
        agent.updateRotation = true;

        animator.speed = 1f;
    }

    //내려찍기 장판
    void ShowStompIndicator()
    {
        stompIndicator.SetActive(true);

        Vector3 origin = transform.position + Vector3.up * 1f;
        RaycastHit hit;

        if (Physics.Raycast(origin, Vector3.down, out hit, 10f, groundLayer))
        {
            stompIndicator.transform.position = hit.point + Vector3.up * -0.01f;
        }

        stompIndicator.transform.rotation = Quaternion.identity;

        StartCoroutine(FillStompVFX(stompIndicator));
    }

    //내려찍기 입팩트
    public void OnStompImpact()
    {
        if (stompIndicator != null)
            stompIndicator.SetActive(false);

        animator.speed = 1f;
    }
    void DoStompDamage()
    {
        Collider[] hits = Physics.OverlapSphere(transform.position, stompRange, targetLayer);

        foreach (var hit in hits)
        {
            Actor actor = hit.GetComponent<Actor>();
            if (actor == null || actor == this || actor.IsDead) continue;

            actor.TakeDamage(stompDamage, 1f);
        }
    }

    IEnumerator StompResumeRoutine()
    {
        yield return new WaitForSeconds(2.5f);

        animator.speed = 0.25f;
    }


    //양팔 - 내려찍기 - 똥 패턴
    IEnumerator SlamExplosionPattern()
    {
        if (isUsingSkill) yield break;
        isUsingSkill = true;
        if (isPhaseChanging) yield break;

        isAttacking = true;
        isComboAttacking = true;

        agent.isStopped = true;
        agent.updateRotation = false;

        Vector3 dir = currentTarget.position - transform.position;
        dir.y = 0;
        transform.rotation = Quaternion.LookRotation(dir);
        attackDirection = dir.normalized;

        animator.SetTrigger("DoubleSlash");

        yield return new WaitUntil(() => isSlashFinished);
        isSlashFinished = false;

        animator.SetTrigger("DdongStomp");
        animator.speed = 1f;

        yield return new WaitUntil(() => isStompStopped);
        isStompStopped = false;

        yield return StartCoroutine(SpawnAndExplodeSequential());

        animator.speed = 1f;
        animator.SetTrigger("ToIdle");

        yield return new WaitForSeconds(explosionDelay);

        slamExplosionTimer = slamExplosionCooldown;

        attackTimer = attackCooldown;

        isComboAttacking = false;
        EndAttack();
        isUsingSkill = false;
        agent.isStopped = false;
        agent.updateRotation = true;
    }


    IEnumerator SpawnAndExplodeSequential()
    {
        int randomCount = Random.Range(6, 10);

        int totalCount = randomCount + 2;

        float spawnDelay = 0.1f;

        activeExplosions = totalCount;

        SpawnSingleCircle(leftHand.position);
        SpawnSingleCircle(rightHand.position);

        yield return new WaitForSeconds(0.6f); 

        for (int i = 0; i < randomCount; i++)
        {
            if (_isDead) yield break;

            float angle = Random.Range(0f, 360f);
            float radius = Random.Range(3f, 8f);

            Vector3 dir = Quaternion.Euler(0, angle, 0) * Vector3.forward;
            Vector3 center = Random.value < 0.5f ? transform.position : currentTarget.position;

            Vector3 pos = center + dir * radius;
            pos.y = 0.05f;

            SpawnSingleCircle(pos);

            yield return new WaitForSeconds(spawnDelay);
        }

        yield return new WaitUntil(() => activeExplosions <= 0);
    }

    void SpawnSingleCircle(Vector3 pos)
    {
        pos.y = 0.05f;

        GameObject indicator = Instantiate(
            circleIndicatorPrefab,
            pos,
            Quaternion.Euler(-90f, 0f, 0f)
        );

        // 범위 표시 통일(EffectLook E10): 크기·차오름은 GrowAndExplode 에서(부품은 루트에 Renderer 가 없음)

        float explodeDelay = Random.Range(minExplodeDelay, maxExplodeDelay);

        StartCoroutine(GrowAndExplode(indicator, pos, explodeDelay));
    }


    //스폰하고 터지는 코드
    IEnumerator GrowAndExplode(GameObject indicator, Vector3 pos, float delay)
    {
        if (indicator == null)
        {
            activeExplosions--;
            yield break;
        }

        // 범위 표시 통일(EffectLook E10): 판정 반지름(explosionRadius) 원이 delay 동안 차오름(옛: 0 → 크기로 커짐)
        var tg = indicator.GetComponent<Telegraph>();
        if (tg != null)
        {
            tg.SetWorldSize(explosionRadius * 2f, explosionRadius * 2f);
            tg.Play(delay);
        }

        float timer = 0f;

        while (timer < delay)
        {
            if (_isDead)
            {
                activeExplosions--;
                yield break;
            }

            timer += Time.deltaTime;

            yield return null;
        }

        if (indicator != null)
            Destroy(indicator, EffectLookRules.FlashTime);   // 범위 표시 통일: 번쩍이 보이게

        SpawnExplosionVFX(pos, explosionRadius, FitAttack.WolfExplosion);   // 이펙트 크기(EffectLook 5b): 폭발 원에 맞춤

        Collider[] hits = Physics.OverlapSphere(pos, explosionRadius, targetLayer);

        foreach (var hit in hits)
        {
            Actor actor = hit.GetComponent<Actor>();
            if (actor == null || actor.IsDead) continue;

            actor.TakeDamage(explosionDamage, 1f);
        }

        activeExplosions--;
    }

    //손에서 생성
    void SpawnTrianglesFromHand(Transform hand)
    {
        float angleStep = 360f / triangleCountPerHand;

        for (int i = 0; i < triangleCountPerHand; i++)
        {
            float baseAngle = i * angleStep;
            float randomOffset = Random.Range(-20f, 20f);
            float finalAngle = baseAngle + randomOffset;

            Quaternion rot = Quaternion.Euler(0, finalAngle, 0);

            Vector3 rayOrigin = hand.position + Vector3.up * 0.5f;
            Vector3 spawnPos = hand.position;

            RaycastHit hit;
            if (Physics.Raycast(rayOrigin, Vector3.down, out hit, 50f, groundLayer))
            {
                spawnPos = hit.point;
            }
            else
            {
                spawnPos.y = 0f;
            }

            spawnPos.y += 0.05f;

            GameObject tri = Instantiate(trianglePrefab, spawnPos, rot);

            TriangleMesh aoe = tri.GetComponent<TriangleMesh>();
            if (aoe != null)
            {
                aoe.Init(spawnPos, tri.transform.forward, triangleLength, triangleWidth);
            }
        }
    }

    //그 삼각형 콤보
    IEnumerator SmashCombo()
    {
        if (isUsingSkill) yield break;
        isUsingSkill = true;
        isAttacking = true;
        isComboAttacking = true;

        agent.isStopped = true;
        agent.updateRotation = false;

        yield return StartCoroutine(GroundSmashPattern());
        yield return new WaitForSeconds(0.5f);

        yield return StartCoroutine(RotateLikeSlash(1f));
        animator.SetTrigger("Claw1");
        yield return new WaitForSeconds(2.0f);

        yield return StartCoroutine(RotateLikeSlash(1f));
        animator.SetTrigger("Claw2");
        yield return new WaitForSeconds(2.0f);

        yield return StartCoroutine(RotateLikeSlash(1f));

        animator.SetTrigger("Down_Final");

        yield return new WaitForSeconds(3.2f);

        triTimer = triCooldown;
        attackTimer = attackCooldown;
        isComboAttacking = false;
        EndAttack();
        isUsingSkill = false;
        agent.isStopped = false;
        agent.updateRotation = true;
    }
    IEnumerator GroundSmashPattern()
    {
        animator.SetTrigger("Down");

        yield return new WaitForSeconds(0.8f); 
    }

    //슬래쉬처럼 바라보기 사용
    IEnumerator RotateLikeSlash(float duration)
    {
        float timer = 0f;

        while (timer < duration)
        {
            timer += Time.deltaTime;

            if (currentTarget != null)
            {
                Vector3 dir = currentTarget.position - transform.position;
                dir.y = 0;

                if (dir.sqrMagnitude > 0.01f)
                {
                    Quaternion targetRot = Quaternion.LookRotation(dir);
                    transform.rotation = Quaternion.Slerp(
                        transform.rotation,
                        targetRot,
                        Time.deltaTime * 5f
                    );

                    finalAttackDir = dir.normalized; 
                }
            }

            yield return null;
        }
    }

    //마지막 삼각형 공격
   public void SpawnFinalTriangle()
    {
        Debug.DrawRay(transform.position, transform.forward * 5f, Color.red, 2f);
        Vector3 dir = transform.forward;
        dir.y = 0f;
        dir.Normalize();

        Quaternion rot = Quaternion.LookRotation(dir);

        Vector3 spawnPos = transform.position;

        if (Physics.Raycast(transform.position + Vector3.up * 0.5f, Vector3.down, out RaycastHit hit, 50f, groundLayer))
        {
            spawnPos = hit.point;
        }

        spawnPos.y += 0.05f;

        GameObject tri = Instantiate(trianglePrefab, spawnPos, rot);

        TriangleMesh aoe = tri.GetComponent<TriangleMesh>();
        if (aoe != null)
        {
            aoe.Init(spawnPos, dir, triangleLength, triangleWidth, 1f);
        }
    }

    IEnumerator TripleSpawnRoutine()
    {
        for (int i = 0; i < 3; i++)
        {
            SpawnFinalTriangle(); 
            yield return new WaitForSeconds(0.7f); 
        }
    }

    //능지 패턴
    IEnumerator LinePatternAttack()
    {
        if (isUsingSkill) yield break;
        isUsingSkill = true;
        if (isPhaseChanging) yield break;

        isAttacking = true;
        isComboAttacking = true;

        agent.isStopped = true;
        agent.updateRotation = false;

        Vector3 dir = currentTarget.position - transform.position;
        dir.y = 0;

        float rotateTime = 0.3f;
        float t = 0f;

        Quaternion startRot = transform.rotation;
        Quaternion targetRot = Quaternion.LookRotation(dir);

        while (t < rotateTime)
        {
            t += Time.deltaTime;
            transform.rotation = Quaternion.Slerp(startRot, targetRot, t / rotateTime);
            yield return null;
        }

        attackDirection = dir.normalized;

        yield return new WaitForSeconds(lineWarningTime);

        animator.SetTrigger("Line");

        yield return StartCoroutine(LinePatternRoutine());

        animator.speed = 1f;

        lineTimer = lineCooldown;

        attackTimer = attackCooldown;

        isComboAttacking = false;

        EndAttack();
        isUsingSkill = false;
        agent.isStopped = false;
        agent.updateRotation = true;
    }

    //능지패턴루틴
    IEnumerator LinePatternRoutine()
    {
        float spacing = 7f;
        float delay = 0.8f;
        float radius = 10f; 

        PatternStep[] steps = new PatternStep[]
        {
        new PatternStep(true, 3),
        new PatternStep(false, 4),
        new PatternStep(true, 4),
        new PatternStep(false, 3),
        };

        Vector3 basePos = transform.position;

        foreach (var step in steps)
        {
            Vector3 center = GetRandomAroundBoss(basePos, radius);

            if (step.isHorizontal)
                SpawnHorizontalLines(center, spacing);
            else
                SpawnVerticalLines(center, spacing);

            yield return new WaitForSeconds(delay);
        }

        yield return new WaitForSeconds(3f);
    }
    List<Vector2Int> usedCells = new List<Vector2Int>();
    struct PatternStep
    {
        public bool isHorizontal;
        public int count;

        public PatternStep(bool isHorizontal, int count)
        {
            this.isHorizontal = isHorizontal;
            this.count = count;
        }
    }

    //가로라인
    void SpawnVerticalLines(Vector3 center, float spacing)
    {
        Vector3 dir = transform.forward;

        for (int i = -1; i <= 1; i++)
        {
            Vector3 pos = center + transform.right * (i * spacing);
            SpawnLineIndicator(pos, dir);
        }
    }

    //세로라인
    void SpawnHorizontalLines(Vector3 center, float spacing)
    {
        Vector3 dir = transform.right;

        for (int i = -1; i <= 1; i++)
        {
            Vector3 pos = center + transform.forward * (i * spacing);
            SpawnLineIndicator(pos, dir);
        }
    }
    //능지패턴생성
    void SpawnLineIndicator(Vector3 pos, Vector3 dir)
    {
        Quaternion rot = Quaternion.LookRotation(dir) * Quaternion.Euler(90f, 0f, 0f);

        GameObject obj = Instantiate(lineIndicatorPrefab, pos, rot);

        LineAOE aoe = obj.GetComponent<LineAOE>();
        if (aoe != null)
        {
            aoe.Init(3f); // 3초 후 터짐
        }
    }

    //보스근처에서 생성
    Vector3 GetRandomAroundBoss(Vector3 basePos, float radius)
    {
        Vector2 randomCircle = Random.insideUnitCircle * radius;

        return basePos +
               transform.right * randomCircle.x +
               transform.forward * randomCircle.y;
    }


    //강화 돌진 패턴
    IEnumerator EnhancedCharge()
    {
        if (isUsingSkill) yield break;
        isUsingSkill = true;

        if (isPhaseChanging || _isDead)
        {
            isUsingSkill = false;
            yield break;
        }

        isAttacking = true;
        isComboAttacking = true;
        isCharging = true;

        agent.isStopped = true;
        agent.updateRotation = false;
        agent.velocity = Vector3.zero;
        agent.ResetPath();

        float currentEnhancedChargeSpeed = isRightHandBroken
            ? enhancedChargeSpeedNormal
            : enhancedChargeSpeedFast;

        animator.SetTrigger("EnhancedChargeReady");

        chargeIndicator.GetComponent<Telegraph>().Play(chargeLockTime);   // 범위 표시 통일: 고정 시간 동안 차오름

        float timer = 0f;

        while (timer < chargeLockTime)
        {
            if (isPhaseChanging || _isDead)
            {
                chargeIndicator.SetActive(false);
                EndAttack();
                isCharging = false;
                isComboAttacking = false;
                isUsingSkill = false;
                yield break;
            }

            timer += Time.deltaTime;

            if (currentTarget != null)
            {
                Vector3 dir = currentTarget.position - transform.position;
                dir.y = 0f;

                if (dir.sqrMagnitude > 0.01f)
                {
                    Quaternion targetRot = Quaternion.LookRotation(dir);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 6f);

                    // 범위 표시 통일(EffectLook E10): 보스 위치에서 앞으로 길이 chargeDistance, 폭 = 몸통 폭
                    chargeIndicator.transform.SetPositionAndRotation(transform.position, Quaternion.LookRotation(transform.forward));
                    chargeIndicator.GetComponent<Telegraph>().SetWorldSize(ChargeIndicatorWidth(), chargeDistance);
                }
            }

            yield return null;
        }

        Vector3 finalDir = transform.forward;
        attackDirection = finalDir;

        chargeIndicator.GetComponent<Telegraph>().Finish();   // 범위 표시 통일: 끄는 대신 번쩍 후 스스로 사라짐

        yield return new WaitForSeconds(chargeStartDelay);

        animator.SetTrigger("EnhancedCharge");

        yield return new WaitForSeconds(0.2f);

        bool hasHit = false;
        float moved = 0f;

        StartCoroutine(SpawnChargeFireProjectiles());

        while (moved < chargeDistance)
        {
            float step = currentEnhancedChargeSpeed * Time.deltaTime;

            transform.position += finalDir * step;
            moved += step;

            if (!hasHit)
            {
                Collider[] hits = Physics.OverlapSphere(transform.position, 1.5f, targetLayer);

                foreach (var hit in hits)
                {
                    Actor actor = hit.GetComponent<Actor>();
                    if (actor == null || actor == this || actor.IsDead) continue;

                    actor.TakeDamage(enhancedChargeDamage, 1f);
                    hasHit = true;
                    break;
                }
            }

            Collider[] envHits = Physics.OverlapSphere(transform.position, 1.2f, LayerMask.GetMask("Environment"));

            if (envHits.Length > 0)
            {
                foreach (var hit in envHits)
                {
                    FractureThis f = hit.GetComponentInParent<FractureThis>();

                    if (f != null && f.gameObject.activeSelf)
                    {
                        f.FractureAndDestroy();

                        if (f.gameObject != hit.gameObject)
                            hit.gameObject.SetActive(false);

                        break;
                    }
                }

                break;
            }

            yield return null;
        }

        yield return new WaitForSeconds(0.3f);
        yield return StartCoroutine(SpinAttackAfterCharge());
        yield return new WaitForSeconds(0.7f);
        yield return StartCoroutine(FinalTriangleAfterCharge());

        yield return new WaitForSeconds(chargeDelay);

        enhancedChargeTimer = enhancedChargeCooldown;

        isCharging = false;
        isComboAttacking = false;
        EndAttack();

        agent.isStopped = false;
        agent.updateRotation = true;
        isUsingSkill = false;
    }

    //2연계 스핀공격
    IEnumerator SpinAttackAfterCharge()
    {
        isAttacking = true;
        isComboAttacking = true;

        agent.isStopped = true;
        agent.velocity = Vector3.zero;
        agent.updateRotation = false;

        ShowSpinIndicator(0.5f);

        yield return new WaitForSeconds(0.5f);

        spinIndicator.GetComponent<Telegraph>().Finish();   // 범위 표시 통일: 번쩍 후 스스로 사라짐

        animator.SetTrigger("Spin");

        yield return new WaitForSeconds(0.6f); 
                                          
        spinTimer = spinCooldown;
    }

    //3연계 삼각형공격

    IEnumerator FinalTriangleAfterCharge()
    {
        yield return new WaitForSeconds(0.3f);

        yield return StartCoroutine(RotateLikeSlash(1f));

        animator.SetTrigger("Down_Triangle");

        yield return new WaitForSeconds(0.8f);
    }

    IEnumerator SpawnChargeFireProjectiles()
    {
        for (int i = 0; i < enhancedChargeProjectileCount; i++)
        {
            if (!isCharging || _isDead) yield break;

            Vector3 targetPos = GetRandomPointAroundPlayer(enhancedChargeThrowRadius);

            GameObject proj = Instantiate(
                enhancedChargeProjectilePrefab != null ? enhancedChargeProjectilePrefab : fireballPrefab,
                upperBodyThrowPoint.position,
                Quaternion.identity
            );

            StartCoroutine(MoveChargeProjectile(proj, targetPos));

            yield return new WaitForSeconds(enhancedChargeProjectileInterval);
        }
    }

    IEnumerator MoveChargeProjectile(GameObject proj, Vector3 targetPos)
    {
        Vector3 start = proj.transform.position;

        float time = 0f;
        float duration = enhancedChargeProjectileDuration;

        while (time < duration)
        {
            if (proj == null) yield break;

            time += Time.deltaTime;
            float t = time / duration;

            Vector3 pos = Vector3.Lerp(start, targetPos, t);
            pos.y += Mathf.Sin(t * Mathf.PI) * 3f;

            proj.transform.position = pos;

            yield return null;
        }

        if (proj != null)
            Destroy(proj);

        StartCoroutine(ChargeFireExplosion(targetPos));
    }

    IEnumerator ChargeFireExplosion(Vector3 pos)
    {
        float radius = enhancedChargeExplosionRadius;

        GameObject indicator = Instantiate(throwIndicatorPrefab, pos, Quaternion.Euler(-90f, 0f, 0f));
        indicator.transform.localScale = Vector3.zero;

        SetIndicatorColor(indicator, Color.red);

        StartCoroutine(GrowIndicator(indicator, radius, throwWarningTime));

        yield return new WaitForSeconds(throwWarningTime);

        if (indicator != null)
            Destroy(indicator, EffectLookRules.FlashTime);   // 범위 표시 통일: 번쩍이 보이게

        SpawnExplosionVFX(pos, radius, FitAttack.WolfChargeField);   // 이펙트 크기(EffectLook 5b): 강화 돌진 장판 원에 맞춤

        Collider[] hits = Physics.OverlapSphere(pos, radius, targetLayer);

        foreach (var hit in hits)
        {
            Actor actor = hit.GetComponent<Actor>();
            if (actor == null || actor.IsDead) continue;

            actor.TakeDamage(enhancedChargeExplosionDamage, 1f);
        }
    }


    //데미지 받는 함수
    public override void TakeDamage(int damage, float severityOverride = -1f, bool isHeavyAttack = false, bool showDamageText = true)
    {
        if (isInvincible || isPhaseChanging) return;

        if (isHit || _isDead) return;
        base.TakeDamage(damage, severityOverride);

        EndHit();
    }


    //----------------멍떄리는 코드
    IEnumerator IdleDelayRoutine(float delay)
    {
        agent.isStopped = true;
        agent.velocity = Vector3.zero;

        yield return new WaitForSeconds(delay);
    }

    //vfx , 애니메이션들

    //할퀴기
    public void SpawnClawVFX()
    {
        if (clawVFXPrefab == null) return;

        Vector3 spawnPos = clawSpawnPoint != null
            ? clawSpawnPoint.position
            : transform.position;

        Quaternion rot = Quaternion.LookRotation(attackDirection);
        rot *= Quaternion.AngleAxis(180f, Vector3.forward);

        GameObject vfx = Instantiate(clawVFXPrefab, spawnPos, rot);

        // 이펙트 크기(EffectLook 5b): 할퀴기 부채꼴 끝(ShowSlashIndicator 와 같은 slashRange × 1.5)에 맞춤 — 손에서 나오는 만큼 덜 키움, 못 맞추면 옛 ×2.8
        vfx.transform.localScale = Vector3.one * EffectFit.Scale(FitAttack.WolfClaw, FitUse.WolfClaw, 2.8f, slashRange * 1.5f, transform.position, attackDirection, spawnPos);

        float vfxSpeed = isRightHandBroken ? brokenHandAnimSpeed : 1f;

        ParticleSystem ps = vfx.GetComponent<ParticleSystem>();
        if (ps != null)
        {
            var main = ps.main;
            main.simulationSpeed = vfxSpeed;

            ps.Play();
        }

        Destroy(vfx, 1.5f / vfxSpeed);
    }

    public void SpawnClawDdongVFX()
    {
        if (clawDdongVFXPrefab == null) return;

        Vector3 spawnPos = clawSpawnPoint != null
            ? clawSpawnPoint.position
            : transform.position;

        Quaternion rot = Quaternion.LookRotation(attackDirection);
        rot *= Quaternion.AngleAxis(180f, Vector3.forward);

        GameObject vfx = Instantiate(clawDdongVFXPrefab, spawnPos, rot);

        // 이펙트 크기(EffectLook 5b): 2단 콤보 2 에서만(콤보 부채꼴이 표시를 남김) 그 부채꼴 끝에 맞춤 — 똥장판 할퀴기는 범위 표시가 없어 옛 ×1.2
        float fitScale = EffectFit.Consume(FitAttack.WolfCombo2)
            ? EffectFit.Scale(FitAttack.WolfCombo2, FitUse.WolfCombo2, 1.2f, EffectLookMeasured.ComboRadius(attackRange), transform.position, attackDirection, spawnPos)
            : 1.2f;
        vfx.transform.localScale = Vector3.one * fitScale;

        Destroy(vfx, 2f);
    }

    public void RightLeftClasVFX()
    {
        if (rightleftVFXPrefab == null) return;

        Vector3 spawnPos = clawSpawnPoint != null
            ? clawSpawnPoint.position
            : transform.position;

        Quaternion rot = Quaternion.LookRotation(attackDirection);
        rot *= Quaternion.AngleAxis(180f, Vector3.forward);

        GameObject vfx = Instantiate(rightleftVFXPrefab, spawnPos, rot);

        vfx.transform.localScale = Vector3.one * 1.25f;

        Destroy(vfx, 2f);
    }

    public void UptoDownClasVFX()
    {
        if (updownVFXPrefab == null) return;

        Vector3 spawnPos = clawSpawnPoint != null
            ? clawSpawnPoint.position
            : transform.position;

        Vector3 dir = attackDirection;
        dir.y = 0f;

        if (dir.sqrMagnitude < 0.001f)
            dir = transform.forward;

        dir.Normalize();

        Quaternion prefabRotation = updownVFXPrefab.transform.rotation;

        Quaternion lookRot = Quaternion.LookRotation(dir);

        Quaternion finalRot = lookRot * prefabRotation;

        GameObject vfx = Instantiate(updownVFXPrefab, spawnPos, finalRot);

        // 이펙트 크기(EffectLook 5b): 2단 콤보 1 에서만 그 부채꼴 끝에 맞춤 — 기본 공격 · 광역기 · 능지 · 삼각형의 같은 이펙트는 범위 표시가 없거나 흩뿌리기라 옛 ×1.6
        float fitScale = EffectFit.Consume(FitAttack.WolfCombo1)
            ? EffectFit.Scale(FitAttack.WolfCombo1, FitUse.WolfCombo1, 1.6f, EffectLookMeasured.ComboRadius(attackRange), transform.position, dir, spawnPos)
            : 1.6f;
        vfx.transform.localScale = Vector3.one * fitScale;

        Destroy(vfx, 2f);
    }


    // ── 이펙트 크기(EffectLook 5b, 명세 E31 · E32 · E33) ──
    // 불 장판 · 폭발 이펙트: 실제 패턴과 조절 창 미리 보기가 같이 씀 — 크기 = 범위 반지름에 맞춘 배율(코드가 크기를 안 건드리던 이펙트라 옛 배율 1)
    void SpawnFireFieldVFX(Vector3 pos, float radius)
    {
        GameObject vfx = Instantiate(fireVFX, pos, Quaternion.identity);
        vfx.transform.localScale *= EffectFit.Scale(FitAttack.WolfFire, FitUse.WolfFire, 1f, radius, pos, Vector3.forward, pos);
        Destroy(vfx, 2f);
    }

    void SpawnExplosionVFX(Vector3 pos, float radius, FitAttack attack)
    {
        GameObject vfx = Instantiate(explosionVFXPrefab, pos, Quaternion.identity);
        vfx.transform.localScale *= EffectFit.Scale(attack, FitUse.WolfExplosion, 1f, radius, pos, Vector3.forward, pos);
        Destroy(vfx, 2f);
    }

    /// 조절 창(G) 미리 보기: 실제 값의 범위 표시가 차오른 뒤 실제와 같은 이펙트 함수(피해 판정 없음). target = 떨어지는 공격의 자리 · 할퀴기 방향
    public void PreviewFit(FitAttack a, Vector3 target) => StartCoroutine(PreviewFitRoutine(a, target));

    IEnumerator PreviewFitRoutine(FitAttack a, Vector3 target)
    {
        const float fill = 0.6f;   // 미리 보기 차오름(실제 공격은 각자의 시간)
        Vector3 dir = target - transform.position; dir.y = 0f;
        if (dir.sqrMagnitude < 0.01f) dir = transform.forward;
        dir.Normalize();
        EffectFit.ForceLogNext = true;
        switch (a)
        {
            case FitAttack.WolfClaw:
                attackDirection = dir;
                ShowSlashIndicator();                                   // 실제와 같은 부채꼴 · 같은 차오름
                yield return new WaitForSeconds(1.5f + 0.3f);
                EffectFit.ForceLogNext = true; SpawnClawVFX();
                break;
            case FitAttack.WolfCombo1:
            case FitAttack.WolfCombo2:
                transform.rotation = Quaternion.LookRotation(dir); attackDirection = dir;
                bool first = a == FitAttack.WolfCombo1;
                Tg.Combo(first ? EffectLookMeasured.WolfComboStompHit : EffectLookMeasured.WolfComboClawHit, attackRange);
                EffectFit.Arm(a);
                yield return new WaitForSeconds(EffectLookMeasured.WolfComboRotate + (first ? EffectLookMeasured.WolfComboStompHit : EffectLookMeasured.WolfComboClawHit));
                EffectFit.ForceLogNext = true;
                if (first) UptoDownClasVFX(); else SpawnClawDdongVFX();
                break;
            case FitAttack.WolfSpin:
                ShowSpinIndicator(fill);                                // 표시를 남김(Arm)
                yield return new WaitForSeconds(fill);
                spinIndicator.GetComponent<Telegraph>().Finish();
                EffectFit.ForceLogNext = true; SpawnSpinVFX();
                break;
            case FitAttack.WolfJump:
                PreviewCircle(transform.position, jumpAttackRange, fill);
                yield return new WaitForSeconds(fill);
                EffectFit.ForceLogNext = true; SpawnJumpVFX();
                break;
            case FitAttack.WolfFire:
                PreviewCircle(target, 4f, fill);                        // FireExplosion 의 radius 와 같은 4
                yield return new WaitForSeconds(fill);
                EffectFit.ForceLogNext = true; SpawnFireFieldVFX(target, 4f);
                break;
            case FitAttack.WolfExplosion:
            case FitAttack.WolfChargeField:
                float r = a == FitAttack.WolfExplosion ? explosionRadius : enhancedChargeExplosionRadius;
                PreviewCircle(target, r, fill);
                yield return new WaitForSeconds(fill);
                EffectFit.ForceLogNext = true; SpawnExplosionVFX(target, r, a);
                break;
        }
    }

    /// 미리 보기용 원 범위 표시(실제와 같은 TG_Circle · 지름 = 반지름 × 2), 차오른 뒤 번쩍하고 스스로 지워짐
    void PreviewCircle(Vector3 pos, float radius, float fill)
    {
        if (circleIndicatorPrefab == null) return;
        var go = Instantiate(circleIndicatorPrefab, pos + Vector3.up * 0.01f, Quaternion.identity);
        var tg = go.GetComponent<Telegraph>();
        if (tg == null) { Destroy(go); return; }
        tg.destroyWhenDone = true;
        tg.SetWorldSize(radius * 2f, radius * 2f);
        tg.Play(fill);
    }

    //포효
    public void SpawnRoarVFX()
    {
        GameObject vfx = Instantiate(roarVFXPrefab, transform.position, Quaternion.identity);

        vfx.transform.localScale = Vector3.one * 4f;

        Destroy(vfx, 2f);
    }

    //물기
    public void SpawnBiteVFX()
    {
        if (biteVFXPrefab == null) return;

        Vector3 spawnPos = headTransform != null
            ? headTransform.position
            : transform.position + transform.forward * 1.0f + Vector3.up * 1.5f;

        Quaternion rot = Quaternion.LookRotation(attackDirection);

        GameObject vfx = Instantiate(biteVFXPrefab, spawnPos, rot);

        Destroy(vfx, 2f);
    }

    //돌기
    public void SpawnSpinVFX()
    {
        if (spinVFXPrefab == null) return;

        Vector3 pos = transform.position;
        pos.y += 0.1f;

        GameObject vfx = Instantiate(spinVFXPrefab, pos, Quaternion.identity);

        // 이펙트 크기(EffectLook 5b): 휘두르기 원(ShowSpinIndicator 가 표시를 남김)에서만 spinAttackRange 에 맞춤 — 던지기 · 회오리는 옛 ×2.3
        float fitScale = EffectFit.Consume(FitAttack.WolfSpin)
            ? EffectFit.Scale(FitAttack.WolfSpin, FitUse.WolfSpin, 2.3f, spinAttackRange, transform.position, transform.forward, pos)
            : 2.3f;
        vfx.transform.localScale = Vector3.one * fitScale;

        Destroy(vfx, 2f);
    }

    //불독 돌기
    public void FirePosSpinVFX()
    {
        if (spinVFXPrefab == null) return;

        Vector3 pos = transform.position;
        pos.y += 0.1f;

        GameObject vfx = Instantiate(spinVFXPrefab, pos, Quaternion.identity);

        vfx.transform.localScale = Vector3.one * 1.4f;

        Destroy(vfx, 2f);
    }

    public void SpawnJumpVFX()
    {
        if (jumpVFXPrefab == null) return;

        Vector3 pos = transform.position;
        pos.y += 0.1f;

        GameObject vfx = Instantiate(jumpVFXPrefab, pos, Quaternion.identity);

        // 이펙트 크기(EffectLook 5b): 점프 원(jumpAttackRange — 착지 자리)에 맞춤, 못 맞추면 옛 ×8.5
        vfx.transform.localScale = Vector3.one * EffectFit.Scale(FitAttack.WolfJump, FitUse.WolfJump, 8.5f, jumpAttackRange, pos, transform.forward, pos);

        Destroy(vfx, 2f);
    }

    IEnumerator FillStompVFX(GameObject vfx)
    {
        // 범위 표시 통일(EffectLook E10): 판정 반지름(stompRange) 원이 stompGrowTime 동안 차오른 뒤 번쩍
        // (옛: 흰→주황→빨강으로 커지고 0.5초 깜빡임 — 깜빡임 함수 FlashVFX 는 지움)
        var tg = vfx.GetComponent<Telegraph>();
        if (tg != null)
        {
            tg.SetWorldSize(stompRange * 2f, stompRange * 2f);
            tg.Play(stompGrowTime);
        }
        yield return new WaitForSeconds(stompGrowTime);

        int explosionVfxCount = 80;
        for (int i = 0; i < explosionVfxCount; i++)
        {
            Vector2 randomCircle = Random.insideUnitCircle * stompRange;

            Vector3 spawnPos = vfx.transform.position + new Vector3(randomCircle.x, 0.5f, randomCircle.y);

            GameObject explosion = Instantiate(fireVFX, spawnPos, Quaternion.identity);
            Destroy(explosion, 2f);
        }
    }

    void ResetAnimSpeed()
    {
        animator.speed = 1f;
    }


    //애니메이션 이벤트 함수들 
    public void OnSlashStart()
    {
        animator.speed = 1.2f;
    }

    public void OnSlashSlow()
    {
        animator.speed = 0.3f;
    }

    public void OnSlashEnd()
    {
        animator.speed = 1f;
        isSlashFinished = true;
    }

    public void OnStompFreeze()
    {
        animator.speed = 0f;
        isStompStopped = true;
    }

    public void OnStompReady()
    {
        ShowStompIndicator();

        animator.speed = 0f;

        StartCoroutine(StompResumeRoutine());
    }

    public void FireDarkShot()
    {
        FireSpreadProjectiles(attackDirection);
    }

    public void OnJumpImpact()
    {
        if (jumpIndicator != null)
            jumpIndicator.SetActive(false);

        DealJumpDamage();
    }
    public void OnThrowProjectile()
    {
        SpawnThrowProjectiles();
    }

    public void OnThrowEnd()
    {
        isThrowFinished = true;
    }

    public void SpawnHandTriangles()
    {
        SpawnTrianglesFromHand(leftHand);
        SpawnTrianglesFromHand(rightHand);
    }

    public void StartFinalTripleAttack()
    {
        StartCoroutine(TripleSpawnRoutine());
    }

    public void OnLineStop()
    {
        animator.speed = 0f;
    }
    public override void ResetEnemy()
    {
        // 부모(Enemy)의 리셋을 먼저 실행해서 타겟(currentTarget)과 어그로를 싹 지웁니다.
        base.ResetEnemy();

        // 진행 중인 보스 패턴 코루틴 강제 종료
        StopAllCoroutines();

        if (agent != null)
        {
            agent.ResetPath();
            agent.velocity = Vector3.zero;
        }

        // 보스 전용 플래그 초기화
        isComboAttacking = false;
        isPhaseChanging = false;
        isInvincible = false;
        isCharging = false;
        isLocked = false;
        isSlashFinished = false;
        isStompStopped = false;
        hasStartedCombat = false;
        activeExplosions = 0;

        // 보스 전용 스킬 타이머 초기화 
        attackTimer = 2f;
        slashTimer = 3f;
        jumpTimer = 6f;
        chargeTimer = 9f;
        spinTimer = 12f;
        darkShotTimer = 5f;
        stompTimer = 8f;
        tornadoTimer = 15f;
        slamExplosionTimer = 10f;

        animator.speed = 1f;
        animator.Rebind();
        animator.Update(0f);

        myCollider.enabled = true;
        ShowModel();
        isRightHandBroken = false;
        if (RightHandPointCollider != null)
        {
            RightHandPointCollider.SetActive(true);
            WeakPoint wp = RightHandPointCollider.GetComponent<WeakPoint>();
            if (wp != null) wp.Init(RightHandPointHP, this);
        }

        if (slashIndicator != null) slashIndicator.SetActive(false);
        if (jumpIndicator != null) jumpIndicator.SetActive(false);
        if (chargeIndicator != null) chargeIndicator.SetActive(false);
        if (spinIndicator != null) spinIndicator.SetActive(false);
        if (stompIndicator != null) stompIndicator.SetActive(false);

        if (tornadoVFX != null) tornadoVFX.SetActive(false);
        if (sandstormInstance != null) Destroy(sandstormInstance);

        currentPhase = BossPhase.Phase1;
    }

    protected override void Die()
    {
        if (_isDead) return;

        StopAllCoroutines();

        if (animator != null)
            animator.speed = 1f;

        if (slashIndicator != null) slashIndicator.SetActive(false);
        if (jumpIndicator != null) jumpIndicator.SetActive(false);
        if (chargeIndicator != null) chargeIndicator.SetActive(false);
        if (spinIndicator != null) spinIndicator.SetActive(false);
        if (stompIndicator != null) stompIndicator.SetActive(false);
        if (tornadoVFX != null) tornadoVFX.SetActive(false);
        if (RightHandPointCollider != null) RightHandPointCollider.SetActive(false);

        if (myCollider != null)
            myCollider.enabled = false;

        base.Die();
    }

    protected override IEnumerator DieRoutine()
    {
        yield return new WaitForSeconds(3f);

        if (agent != null)
            agent.enabled = false;

        Destroy(gameObject);
    }

    #region 보스 사운드 Animation Event

    public void PlayBiteSound()
    {
        SoundManager.Instance.PlaySound("WolfBite");
    }

    public void PlaySlamSound()
    {
        SoundManager.Instance.PlaySound("WolfSlam");
    }

    public void PlayJumpSound()
    {
        SoundManager.Instance.PlaySound("WolfJump");
    }

    public void PlayPhase1RoarSound()
    {
        SoundManager.Instance.PlaySound("WolfPhase1Roar");
    }

    public void PlayPhase2RoarSound()
    {
        SoundManager.Instance.PlaySound("WolfPhase2Roar");
    }

    public void PlayTornadoSound()
    {
        SoundManager.Instance.PlaySound("WolfTornado");
    }

    public void PlayJumpLandSound()
    {
        SoundManager.Instance.PlaySound("WolfJumpLand");
    }

    public void PlayFireballSound()
    {
        SoundManager.Instance.PlaySound("WolfFireball");
    }

    public void PlayFireballExplosionSound()
    {
        SoundManager.Instance.PlaySound("WolfFireballExplosion");
    }

    public void PlaySwingSound()
    {
        SoundManager.Instance.PlaySound("WolfSwing");
    }

    public void PlaySpinSound()
    {
        SoundManager.Instance.PlaySound("WolfSpin");
    }

    public void PlayPoisonExplosionSound()
    {
        SoundManager.Instance.PlaySound("PoisonExplosion");
    }

    public void PlayWolfDieSound()
    {
        SoundManager.Instance.PlaySound("WolfDie");
    }

    public void PlayWolfDashSound()
    {
        SoundManager.Instance.PlaySound("WolfDash");
    }


    #endregion

}
