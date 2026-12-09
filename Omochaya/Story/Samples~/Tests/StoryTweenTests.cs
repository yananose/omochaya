namespace OmochayaTests
{
    using System.Collections;
    using NUnit.Framework;
    using UnityEngine;
    using UnityEngine.TestTools;
    using Omochaya;
    using Omochaya.HiddenStory;

    public class StoryTweenTests : StoryTestBase
    {
        GameObject testObj;
        Transform testTransform;

        sealed class FloatBox
        {
            public float Value;
        }

        sealed class RectBox
        {
            public Rect Value;
        }

        readonly struct TestRectCarrier : Mover.ICarrier<Rect>
        {
            readonly Component owner;
            readonly RectBox box;

            public TestRectCarrier(Component owner, RectBox box)
            {
                this.owner = owner;
                this.box = box;
            }

            public Component Component => this.owner;
            public Component Owner => this.owner;
            public Rect Current => this.box.Value;
            public void SetCurrent(Rect current) => this.box.Value = current;
        }

        readonly struct SkipTimeSource : StoryTween.ITimeSource
        {
            public double TimeAsDouble => 0.0;
            public double DeltaTime => 0.016;
            public bool IsSkip => true;
        }

        readonly struct BoxUpdater : Story.IUpdater
        {
            readonly FloatBox box;
            public BoxUpdater(FloatBox box) => this.box = box;
            public void Update(float now) => this.box.Value = now;
        }

        public override void Setup()
        {
            base.Setup();
            this.testObj = new GameObject("TweenTestObject");
            this.testTransform = this.testObj.transform;
        }

        public override IEnumerator Teardown()
        {
            if (this.testObj != null)
            {
                UnityEngine.Object.DestroyImmediate(this.testObj);
                this.testObj = null;
                this.testTransform = null;
            }
            return base.Teardown();
        }

        // ------------------------------------------------------------------------
        // Ease（イージング評価・プリセット整合性・合成加工）のテスト
        // ------------------------------------------------------------------------

        [Test]
        public void Ease_CurveImplが正確に評価されアロケーションが発生しないこと()
        {
            var linearCurve = AnimationCurve.Linear(0f, 0f, 1f, 1f);
            var ease = linearCurve.ToEase();
            ease.Calc(0f); // 初回JIT影響を除外

            float v0, vHalf, v1;
            Utils.GCAlloc = 0;
            using (Utils.Check())
            {
                v0 = ease.Calc(0.0f);
                vHalf = ease.Calc(0.5f);
                v1 = ease.Calc(1.0f);
            }
            Utils.LogGCAlloc();

            Assert.AreEqual(0.0f, v0, "進行度0での評価が間違っています");
            Assert.AreEqual(0.5f, vHalf, "進行度0.5での評価が間違っています");
            Assert.AreEqual(1.0f, v1, "進行度1での評価が間違っています");

            var nullEase = Story.Ease.Curve(null);
            Assert.DoesNotThrow(() => nullEase.Calc(0.5f), "Nullのカーブが渡された場合に例外が発生してはいけません");
            Assert.AreEqual(0.5f, nullEase.Calc(0.5f), "Null時は進行度がそのまま返却されるべきです");
        }

        [Test]
        public void Ease_全プリセットでEaseFastとEaseCompactの評価結果が一致し境界値が正確であること()
        {
            Assert.AreNotEqual(
                Story.EaseFast.ElasticAcc.Calc(0.2f),
                Story.EaseFast.ElasticDec.Calc(0.2f),
                "ElasticAccとElasticDecは異なる減衰特性を持つべき");

            float[] samples = { 0f, 0.2f, 0.5f, 0.8f, 1f };

            foreach (var t in samples)
            {
                Assert.AreEqual(Story.EaseFast.None.Calc(t), new Story.EaseCompact.Impl(Story.EaseCompact.Type.None).Calc(t));
                Assert.AreEqual(Story.EaseFast.Reverse.Calc(t), new Story.EaseCompact.Impl(Story.EaseCompact.Type.Reverse).Calc(t));
                Assert.AreEqual(Story.EaseFast.SineAcc.Calc(t), new Story.EaseCompact.Impl(Story.EaseCompact.Type.SineAcc).Calc(t));
                Assert.AreEqual(Story.EaseFast.SineDec.Calc(t), new Story.EaseCompact.Impl(Story.EaseCompact.Type.SineDec).Calc(t));
                Assert.AreEqual(Story.EaseFast.QuadAcc.Calc(t), new Story.EaseCompact.Impl(Story.EaseCompact.Type.QuadAcc).Calc(t));
                Assert.AreEqual(Story.EaseFast.QuadDec.Calc(t), new Story.EaseCompact.Impl(Story.EaseCompact.Type.QuadDec).Calc(t));
                Assert.AreEqual(Story.EaseFast.CubicAcc.Calc(t), new Story.EaseCompact.Impl(Story.EaseCompact.Type.CubicAcc).Calc(t));
                Assert.AreEqual(Story.EaseFast.CubicDec.Calc(t), new Story.EaseCompact.Impl(Story.EaseCompact.Type.CubicDec).Calc(t));
                Assert.AreEqual(Story.EaseFast.QuartAcc.Calc(t), new Story.EaseCompact.Impl(Story.EaseCompact.Type.QuartAcc).Calc(t));
                Assert.AreEqual(Story.EaseFast.QuartDec.Calc(t), new Story.EaseCompact.Impl(Story.EaseCompact.Type.QuartDec).Calc(t));
                Assert.AreEqual(Story.EaseFast.SqrtAcc.Calc(t), new Story.EaseCompact.Impl(Story.EaseCompact.Type.SqrtAcc).Calc(t));
                Assert.AreEqual(Story.EaseFast.SqrtDec.Calc(t), new Story.EaseCompact.Impl(Story.EaseCompact.Type.SqrtDec).Calc(t));
                Assert.AreEqual(Story.EaseFast.ExpoAcc.Calc(t), new Story.EaseCompact.Impl(Story.EaseCompact.Type.ExpoAcc).Calc(t));
                Assert.AreEqual(Story.EaseFast.ExpoDec.Calc(t), new Story.EaseCompact.Impl(Story.EaseCompact.Type.ExpoDec).Calc(t));
                Assert.AreEqual(Story.EaseFast.CircAcc.Calc(t), new Story.EaseCompact.Impl(Story.EaseCompact.Type.CircAcc).Calc(t));
                Assert.AreEqual(Story.EaseFast.CircDec.Calc(t), new Story.EaseCompact.Impl(Story.EaseCompact.Type.CircDec).Calc(t));
                Assert.AreEqual(Story.EaseFast.BackAcc.Calc(t), new Story.EaseCompact.Impl(Story.EaseCompact.Type.BackAcc).Calc(t));
                Assert.AreEqual(Story.EaseFast.BackDec.Calc(t), new Story.EaseCompact.Impl(Story.EaseCompact.Type.BackDec).Calc(t));
                Assert.AreEqual(Story.EaseFast.ElasticAcc.Calc(t), new Story.EaseCompact.Impl(Story.EaseCompact.Type.ElasticAcc).Calc(t));
                Assert.AreEqual(Story.EaseFast.ElasticDec.Calc(t), new Story.EaseCompact.Impl(Story.EaseCompact.Type.ElasticDec).Calc(t));
                Assert.AreEqual(Story.EaseFast.BounceAcc.Calc(t), new Story.EaseCompact.Impl(Story.EaseCompact.Type.BounceAcc).Calc(t));
                Assert.AreEqual(Story.EaseFast.BounceDec.Calc(t), new Story.EaseCompact.Impl(Story.EaseCompact.Type.BounceDec).Calc(t));
            }

            // Reverse 以外の全プリセットは 0f -> 0f, 1f -> 1f となること
            foreach (Story.EaseCompact.Type type in System.Enum.GetValues(typeof(Story.EaseCompact.Type)))
            {
                var impl = new Story.EaseCompact.Impl(type);
                if (type == Story.EaseCompact.Type.Reverse)
                {
                    Assert.IsTrue(Mathf.Approximately(1f, impl.Calc(0f)));
                    Assert.IsTrue(Mathf.Approximately(0f, impl.Calc(1f)));
                }
                else
                {
                    Assert.IsTrue(Mathf.Approximately(0f, impl.Calc(0f)), $"{type} の開始値が0fであるべき");
                    Assert.IsTrue(Mathf.Approximately(1f, impl.Calc(1f)), $"{type} の終了値が1fであるべき");
                }
            }
        }

        [Test]
        public void Ease_合成や加工を行う拡張メソッドが例外なく動作し_境界値が正確であること()
        {
            // 初回JIT・静的初期化を先に済ませる
            _ = Story.Ease.SineDec.Stitch(Story.Ease.SineAcc).Calc(0.5f);
            _ = Story.Ease.SineAcc.Stitch(Story.Ease.None).Stitch(Story.Ease.SineDec).Calc(0.5f);
            _ = Story.Ease.QuadAcc.Stitch(Story.Ease.QuadDec).Stitch(Story.Ease.SineAcc.Stitch(Story.Ease.SineDec)).Calc(0.5f);
            _ = Story.Ease.SineAcc.FromTo(10f, 20f).Fix().Calc(0.5f);
            _ = Story.Ease.QuadAcc.Reverse().Calc(0.5f);
            _ = Story.Ease.PowAcc(3f).Calc(0.5f);
            _ = Story.Ease.PowDec(3f).Calc(0.5f);

            float s2Start, s2Mid, s2End;
            float s3Start, s3End;
            float s4Start, s4End;
            float fixStart, fixEnd;
            float revStart, revEnd;
            float powAccMid, powDecMid;

            Utils.GCAlloc = 0;
            using (Utils.Check())
            {
                // 1. 2段・3段・4段 Stitch のテスト
                var stitch2 = Story.Ease.SineDec.Stitch(Story.Ease.SineAcc);
                s2Start = stitch2.Calc(0f);
                s2Mid = stitch2.Calc(0.5f);
                s2End = stitch2.Calc(1f);

                var stitch3 = Story.Ease.SineAcc.Stitch(Story.Ease.None).Stitch(Story.Ease.SineDec);
                s3Start = stitch3.Calc(0f);
                s3End = stitch3.Calc(1f);

                var stitch4 = Story.Ease.QuadAcc.Stitch(Story.Ease.QuadDec).Stitch(Story.Ease.SineAcc.Stitch(Story.Ease.SineDec));
                s4Start = stitch4.Calc(0f);
                s4End = stitch4.Calc(1f);

                // 2. Fix のテスト（正規化）
                var fixEase = Story.Ease.SineAcc.FromTo(10f, 20f).Fix();
                fixStart = fixEase.Calc(0f);
                fixEnd = fixEase.Calc(1f);

                // 3. Reverse と PowAcc / PowDec のテスト
                var reverseEase = Story.Ease.QuadAcc.Reverse();
                revStart = reverseEase.Calc(0f);
                revEnd = reverseEase.Calc(1f);

                powAccMid = Story.Ease.PowAcc(3f).Calc(0.5f);
                powDecMid = Story.Ease.PowDec(3f).Calc(0.5f);
            }
            Utils.LogGCAlloc();

            Assert.AreEqual(0f, s2Start);
            Assert.IsTrue(Mathf.Approximately(0.5f, s2Mid));
            Assert.AreEqual(1f, s2End);
            Assert.AreEqual(0f, s3Start);
            Assert.AreEqual(1f, s3End);
            Assert.AreEqual(0f, s4Start);
            Assert.AreEqual(1f, s4End);
            Assert.AreEqual(0f, fixStart);
            Assert.AreEqual(1f, fixEnd);
            Assert.AreEqual(1f, revStart);
            Assert.AreEqual(0f, revEnd);
            Assert.IsTrue(Mathf.Approximately(0.125f, powAccMid));
            Assert.IsTrue(Mathf.Approximately(0.875f, powDecMid));
        }

        // ------------------------------------------------------------------------
        // ライフサイクル・エッジケース・回帰テスト
        // ------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Tween_オーナーのGameObjectが破壊されるとTweenが安全にキャンセルされること()
        {
            var task = this.testTransform.TweenLocalPosition().To(Vector3.one * 100f).Interval(10f);
            task.Start();

            yield return null;

            UnityEngine.Object.Destroy(this.testObj);
            this.testObj = null;

            yield return null;

            Assert.IsFalse(task.IsValid, "オーナーとなるオブジェクトが破壊された場合、タスクは安全にキャンセルされ無効になるべき");
        }

        [UnityTest]
        public IEnumerator Tween_破棄済みコンポーネントに対してIntervalやSpeedを生成開始しても例外なく即無効化されること()
        {
            var parentCompleted = false;
            var parentSawValidResult = true;

            var deadObj = new GameObject("DeadTweenTarget");
            var deadTr = deadObj.transform;
            UnityEngine.Object.DestroyImmediate(deadObj);

            // 1. Interval(1f) と Interval(0f)
            var tInterval = deadTr.TweenLocalPosition().To(Vector3.one).Interval(1f);
            Assert.IsFalse(tInterval.Start(), "破棄済みコンポーネントのInterval Tweenは開始即終了(false)するべき");
            Assert.IsFalse(tInterval.IsValid);

            var tImmediate = deadTr.TweenLocalPosition().To(Vector3.one).Interval(0f);
            Assert.IsFalse(tImmediate.Start(), "破棄済みコンポーネントのInterval(0f)も例外を出さず即終了するべき");
            Assert.IsFalse(tImmediate.IsValid);

            // 2. Speed 指定（タスク生成時の GetLength で MissingReferenceException が出ないこと）
            var start = Story.GetStart();
            var initialStart = start;
            var tSpeed = deadTr.TweenLocalPosition().To(Vector3.one).Speed(10f, ref start);
            Assert.AreEqual(initialStart, start, "破棄済みコンポーネントではstart時刻も加算されないべき");
            Assert.IsFalse(tSpeed.Start());
            Assert.IsFalse(tSpeed.IsValid);

            // 3. 生存している別オーナーを引数に渡した場合でも、対象コンポーネント自身が破棄済みなら安全に無効化されること
            var tWithAliveOwner = deadTr.TweenLocalPosition(this.owner).To(Vector3.one).Speed(10f);
            Assert.IsFalse(tWithAliveOwner.Start());
            Assert.IsFalse(tWithAliveOwner.IsValid);

            // 4. 生存中の親タスクから await した場合も例外を出さず HasValidResult == false で通過すること
            var parent = ParentTask(deadTr);
            parent.Start(this.owner);

            Assert.IsTrue(parentCompleted);
            Assert.IsFalse(parentSawValidResult, "破棄済み対象のTweenはキャンセル扱いのためHasValidResultはfalseになるべき");
            Assert.IsFalse(parent.IsValid);

            yield return null;
            Utils.LogGCAlloc();

            async Story.Task ParentTask(Transform target)
            {
                await target.TweenLocalPosition().To(Vector3.one).Speed(10f);
                parentSawValidResult = Story.HasValidResult();
                parentCompleted = true;
            }
        }

        [UnityTest]
        public IEnumerator Tween_Intervalが0の場合は即座に完了しBy相対指定やEase終点値も正しく適用されること()
        {
            // 1. 通常の To + Interval(0f)
            this.testTransform.localPosition = Vector3.zero;
            var taskTo = this.testTransform.TweenLocalPosition().To(Vector3.one).Interval(0f);
            Assert.IsFalse(taskTo.Start());
            Assert.IsFalse(taskTo.IsValid);
            Assert.AreEqual(Vector3.one, this.testTransform.localPosition);

            // 2. By 相対指定 + Interval(0f)（ワープせず現在値に加算されること）
            this.testTransform.localPosition = new Vector3(10f, 20f, 30f);
            var taskBy = this.testTransform.TweenLocalPosition().By(x: 5f, y: -3f).Interval(0f);
            Assert.IsFalse(taskBy.Start());
            Assert.AreEqual(new Vector3(15f, 17f, 30f), this.testTransform.localPosition, "Interval(0f)でもByの相対加算が正確に適用されるべき");

            // 3. Ease.Reverse + Interval(0f)（ease.Calc(1f) == 0f が反映されること）
            this.testTransform.localPosition = new Vector3(10f, 0f, 0f);
            var taskRev = this.testTransform.TweenLocalPosition().To(x: 50f).Interval(0f, Story.Ease.Reverse);
            Assert.IsFalse(taskRev.Start());
            Assert.AreEqual(10f, this.testTransform.localPosition.x, "Ease.Reverse指定時はCalc(1f)==0fのため初期値が適用されるべき");

            Utils.LogGCAlloc();
            yield return null;
        }

        [UnityTest]
        public IEnumerator Tween_Speedが0の場合は移動せずに即座に完了すること()
        {
            var from = new Vector3(3f, 4f, 5f);
            var to = Vector3.one * 100f;
            this.testTransform.localPosition = from;

            var task = this.testTransform.TweenLocalPosition().To(to).Speed(0f);
            Assert.IsFalse(task.Start());
            Assert.IsFalse(task.IsValid, "Speedが0の場合は即座に完了しているべき");
            Assert.AreEqual(from, this.testTransform.localPosition, "Speedが0の場合、移動は発生せず初期値のままであるべき");

            Utils.LogGCAlloc();
            yield return null;
        }

        [Test]
        public void Tween_StepperでIsSkipが有効なTimeSourceを使用した場合にIntervalが1秒超でも1ステップで完了すること()
        {
            var box = new FloatBox { Value = -1f };
            var updater = new BoxUpdater(box);
            var start = 0.0;

            var stepper = new Story.Stepper<SkipTimeSource>(5.0f, ref start);
            var isBusy = stepper.Step(updater, Story.Ease.None);

            Assert.IsFalse(isBusy, "IsSkipがtrueの場合はintervalが1秒を超えていても1回で完了(false)するべき");
            Assert.AreEqual(1.0f, box.Value, "完了時に終点値(1f)が更新されているべき");
        }

        [UnityTest]
        public IEnumerator Tween_Stopにより手動でキャンセルした場合_その時点の値で更新が停止すること()
        {
            this.testTransform.localPosition = Vector3.zero;

            var task = this.testTransform.TweenLocalPosition().To(x: 100f).Interval(1f);
            task.Start();

            yield return null;
            yield return null;
            yield return null;

            task.Stop();
            var stoppedX = this.testTransform.localPosition.x;

            yield return null;
            yield return null;

            var pos = this.testTransform.localPosition;
            Assert.IsFalse(task.IsValid, "Stop後はタスクが無効になっているべき");
            Assert.AreEqual(stoppedX, pos.x, "Stop後は値がそれ以上変化しないべき");
            Assert.IsTrue(pos.x > 0f && pos.x < 100f, $"Tweenは途中で停止しているべき（現在のX座標: {pos.x}）");

            Utils.LogGCAlloc();
        }

        // ------------------------------------------------------------------------
        // 移動・回転・色・各型マッパーおよび時間制御のテスト
        // ------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Tween_By指定による相対移動が開始時点の現在値に正しく加算されること()
        {
            var task = this.testTransform.TweenLocalPosition().By(new Vector3(10f, 0f, 0f)).Interval(0.08f);

            // 生成後・Start前に現在値を変更しても、Start時点の値に対して加算されること
            this.testTransform.localPosition = new Vector3(1f, 2f, 3f);
            task.Start();

            while (task.IsValid) { yield return null; }

            Assert.AreEqual(new Vector3(11f, 2f, 3f), this.testTransform.localPosition);
            Utils.LogGCAlloc();
        }

        [UnityTest]
        public IEnumerator Tween_QuaternionのBy指定およびSpeed指定で回転角に応じた正確な時間で完了すること()
        {
            // 1. Interval での相対回転 (45 + 90 = 135度)
            this.testTransform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            var delta90 = Quaternion.Euler(0f, 90f, 0f);
            var intervalTask = this.testTransform.TweenLocalRotation().By(delta90).Interval(0.08f);
            intervalTask.Start();

            while (intervalTask.IsValid) { yield return null; }

            Assert.IsTrue(Mathf.Abs(Mathf.DeltaAngle(135f, this.testTransform.localEulerAngles.y)) < 0.1f,
                $"Quaternionの相対回転(By)が正しく乗算されているべき（実測: {this.testTransform.localEulerAngles.y}）");

            // 2. By + Speed での回転角距離計算 (45度 / 450度毎秒 = 0.1秒。旧バグの180度固定なら0.4秒かかる)
            this.testTransform.localRotation = Quaternion.Euler(0f, 30f, 0f);
            var delta45 = Quaternion.Euler(0f, 45f, 0f);
            var start = Story.GetStart();
            var expectedEnd = start + 0.1;

            var startTime = Time.time;
            var speedTask = this.testTransform.TweenLocalRotation().By(delta45).Speed(450f, ref start);

            Assert.AreEqual(expectedEnd, start, 0.001, "Quaternion.By.Speedでref startが45度分の所要時間(0.1秒)だけ進んでいるべき");

            speedTask.Start();
            while (speedTask.IsValid && Time.time - startTime < 1.0f) { yield return null; }

            var actualDuration = Time.time - startTime;
            Assert.IsTrue(actualDuration >= 0.09f && actualDuration < 0.25f,
                $"45度回転・速度450度/秒は約0.1秒で完了するべき（実測: {actualDuration}秒）");
            Assert.IsTrue(Mathf.Abs(Mathf.DeltaAngle(75f, this.testTransform.localEulerAngles.y)) < 0.1f);

            Utils.LogGCAlloc();
        }

        [UnityTest]
        public IEnumerator Tween_Speed指定による移動が距離に基づいた正確な時間で完了すること()
        {
            this.testTransform.localPosition = Vector3.zero;
            var targetPos = new Vector3(100f, 0f, 0f);
            var speed = 500f;
            var expectedDuration = 0.2f;

            var startTime = Time.time;
            var task = this.testTransform.TweenLocalPosition().To(targetPos).Speed(speed);
            task.Start();

            while (task.IsValid)
            {
                yield return null;
                if (Time.time - startTime > 2.0f) { break; }
            }

            var actualDuration = Time.time - startTime;
            Assert.AreEqual(targetPos, this.testTransform.localPosition);
            Assert.IsTrue(actualDuration >= expectedDuration && actualDuration < expectedDuration + 0.1f,
                $"Speed指定による所要時間({expectedDuration}秒)が正確に計算されているべき（実測: {actualDuration}秒）");

            Utils.LogGCAlloc();
        }

        [UnityTest]
        public IEnumerator Tween_一部の成分のみを指定した並列補間および各型のSet即時反映が正しく機能すること()
        {
            // 1. Vector3 の別軸並列補間
            this.testTransform.localPosition = new Vector3(1f, 2f, 3f);
            var taskX = this.testTransform.TweenLocalPosition().To(x: 10f).Interval(0.08f);
            var taskY = this.testTransform.TweenLocalPosition().To(y: 20f).Interval(0.08f);
            taskX.Start();
            taskY.Start();

            while (taskX.IsValid || taskY.IsValid) { yield return null; }
            Assert.AreEqual(new Vector3(10f, 20f, 3f), this.testTransform.localPosition);

            // 2. Color の部分成分補間と Set
            var spriteRenderer = this.testObj.AddComponent<SpriteRenderer>();
            spriteRenderer.color = new Color(1f, 0f, 0f, 1f);
            var colorTask = spriteRenderer.TweenColor().To(a: 0.5f).Interval(0.08f);
            colorTask.Start();
            while (colorTask.IsValid) { yield return null; }

            Assert.AreEqual(new Color(1f, 0f, 0f, 0.5f), spriteRenderer.color);
            spriteRenderer.TweenColor().Set(g: 0.75f);
            Assert.AreEqual(new Color(1f, 0.75f, 0f, 0.5f), spriteRenderer.color);

            // 3. Vector2 (RectTransform) の部分成分 By と Set
            var uiObj = new GameObject("RectTarget", typeof(RectTransform));
            try
            {
                var rt = uiObj.GetComponent<RectTransform>();
                rt.anchoredPosition = new Vector2(5f, 10f);
                rt.TweenAnchoredPosition().Set(x: 12f);
                Assert.AreEqual(new Vector2(12f, 10f), rt.anchoredPosition);

                var v2Task = rt.TweenAnchoredPosition().By(y: 8f).Interval(0.05f);
                v2Task.Start();
                while (v2Task.IsValid) { yield return null; }
                Assert.AreEqual(new Vector2(12f, 18f), rt.anchoredPosition);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(uiObj);
            }

            // 4. Rect と Float (Camera FOV クランプ含む) の部分成分補間と Set
            var cam = this.testObj.AddComponent<Camera>();
            cam.TweenFieldOfView().Set(200f);
            Assert.AreEqual(179.0f, cam.fieldOfView, 0.001f, "Camera.fieldOfViewは上限179.0fにクランプされるべき");

            var rectBox = new RectBox { Value = new Rect(1f, 2f, 10f, 20f) };
            var rectCarrier = new TestRectCarrier(this.testTransform, rectBox);
            rectCarrier.Set(x: 5f, h: 30f);
            Assert.AreEqual(new Rect(5f, 2f, 10f, 30f), rectBox.Value);

            var rectTask = rectCarrier.By(y: 3f, w: 15f).Interval(0.05f);
            rectTask.Start();
            while (rectTask.IsValid) { yield return null; }
            Assert.AreEqual(new Rect(5f, 5f, 25f, 30f), rectBox.Value);

            Utils.LogGCAlloc();
        }

        [UnityTest]
        public IEnumerator Tween_UnscaledIntervalおよびUnscaledTweenがTimeScaleゼロでも進行すること()
        {
            var originalTimeScale = Time.timeScale;
            var box = new FloatBox { Value = 0f };
            this.testTransform.localPosition = Vector3.zero;

            Time.timeScale = 0f;
            try
            {
                var moverTask = this.testTransform.TweenLocalPosition().To(Vector3.one).UnscaledInterval(0.08f);
                var directTask = Story.UnscaledTween(0.08f, box, static (b, now) => b.Value = now);
                moverTask.Start();
                directTask.Start(this.owner);

                var startTime = Time.realtimeSinceStartup;
                while ((moverTask.IsValid || directTask.IsValid) && Time.realtimeSinceStartup - startTime < 1.0f)
                {
                    yield return null;
                }

                Assert.IsFalse(moverTask.IsValid);
                Assert.IsFalse(directTask.IsValid);
                Assert.AreEqual(Vector3.one, this.testTransform.localPosition);
                Assert.AreEqual(1f, box.Value);
            }
            finally
            {
                Time.timeScale = originalTimeScale;
            }

            Utils.LogGCAlloc();
        }

        [UnityTest]
        public IEnumerator Tween_デリゲートによるStoryTween直接呼び出しが境界値を含めアロケーションなしで動作すること()
        {
            var box = new FloatBox { Value = -1f };

            // 1. interval = 0f は即座に ease.Calc(1f) を適用して完了
            var zeroIntervalTask = Story.Tween(0f, box, static (b, now) => b.Value = now, Story.Ease.Reverse);
            Assert.IsFalse(zeroIntervalTask.Start(this.owner));
            Assert.AreEqual(0f, box.Value, "interval=0かつEase.Reverse時は0fが即適用されるべき");

            // 2. speed = 0f は即座に from 値を適用して完了
            var zeroSpeedTask = Story.Tween(15f, 99f, 0f, box, static (b, now) => b.Value = now);
            Assert.IsFalse(zeroSpeedTask.Start(this.owner));
            Assert.AreEqual(15f, box.Value, "speed=0時はfrom値(15f)が即適用されるべき");

            // 3. 通常進行
            var from = 1f;
            var to = 3f;
            this.testTransform.localPosition = Vector3.zero;

            var task = Story.Tween(from, to, 100f, this.testTransform, static (self, now) => self.localPosition = new(now, 0f, 0f));
            task.Start(this.testTransform);
            Assert.AreEqual(from, this.testTransform.localPosition.x);

            while (task.IsValid) { yield return null; }
            Assert.AreEqual(to, this.testTransform.localPosition.x);

            Utils.LogGCAlloc();
        }

        [UnityTest]
        public IEnumerator Tween_開始時間を未来に設定した遅延起動およびref_start連続スケジュールが機能すること()
        {
            this.testTransform.localPosition = Vector3.zero;

            var baseStart = Story.GetStart();
            var start = baseStart + 0.15;

            // 0.15秒後に第1段(0.08秒: x -> 10)、続けて第2段(0.08秒: x -> 20) を予約
            var task1 = this.testTransform.TweenLocalPosition().To(x: 10f).Interval(0.08f, ref start);
            var task2 = this.testTransform.TweenLocalPosition().To(x: 20f).Interval(0.08f, ref start);

            Assert.AreEqual(baseStart + 0.15 + 0.16, start, 0.001, "ref startに両方のIntervalが累積加算されているべき");

            var combined = task1.With(task2);
            combined.Start(this.owner);

            // 開始時刻前の確認
            var waitStart = Time.time;
            while (Time.time - waitStart < 0.08f) { yield return null; }
            Assert.AreEqual(0f, this.testTransform.localPosition.x, "開始時刻に達するまでは値が更新されないべき");

            // 全完了まで待機
            while (combined.IsValid && Time.time - waitStart < 1.5f) { yield return null; }

            Assert.AreEqual(20f, this.testTransform.localPosition.x, "連続スケジュールされた第2段の最終値で完了するべき");
            Utils.LogGCAlloc();
        }

        [UnityTest]
        public IEnumerator Tween_awaitにより連続待機してもStockが再利用され定常アロケーションが発生しないこと()
        {
            var isCompleted = false;
            var tb = this.testObj.AddComponent<Story.Behaviour>();

            // i=0 の初回生成は Start() 時（Update外）に行われ、完了後に返却された Stock ノードを
            // i=1, 2 の Update 内動的生成で再利用するため GCAlloc == 0 になること
            var task = AwaitTestTask();
            task.Start(tb);

            while (task.IsValid) { yield return null; }

            Assert.IsTrue(isCompleted);
            Assert.AreEqual(Vector3.one, this.testTransform.localPosition);
            Utils.LogGCAlloc();

            async Story.Task AwaitTestTask()
            {
                for (int i = 0; i < 3; i++)
                {
                    this.testTransform.localPosition = Vector3.zero;
                    await this.testTransform.TweenLocalPosition().To(Vector3.one).Interval(0.04f);
                }
                isCompleted = true;
            }
        }
    }
}
