namespace OmochayaTests
{
    using System.Collections;
    using NUnit.Framework;
    using UnityEngine;
    using UnityEngine.UI;
    using UnityEngine.TestTools;
    using TMPro;
    using Omochaya;
    using Omochaya.HiddenStoryTween;

    public class StoryTweenTests : StoryTweenTestBase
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
            public Rect Current => this.box.Value;
            public void SetCurrent(Rect current) => this.box.Value = current;
        }

        readonly struct SkipTimeSource : ITimeSource
        {
            public double TimeAsDouble => 0.0;
            public double DeltaTime => 0.016;
            public bool IsSkip => true;
        }

        readonly struct BoxUpdater : StoryTween.IUpdater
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

            var nullEase = StoryTween.Ease.Curve(null);
            Assert.DoesNotThrow(() => nullEase.Calc(0.5f), "Nullのカーブが渡された場合に例外が発生してはいけません");
            Assert.AreEqual(0.5f, nullEase.Calc(0.5f), "Null時は進行度がそのまま返却されるべきです");
        }

        [Test]
        public void Ease_全プリセットでEaseFastとEaseCompactの評価結果が一致し境界値が正確であること()
        {
            Assert.AreNotEqual(
                StoryTween.EaseFast.ElasticAcc.Calc(0.2f),
                StoryTween.EaseFast.ElasticDec.Calc(0.2f),
                "ElasticAccとElasticDecは異なる減衰特性を持つべき");

            float[] samples = { 0f, 0.2f, 0.5f, 0.8f, 1f };

            foreach (var t in samples)
            {
                Assert.AreEqual(StoryTween.EaseFast.None.Calc(t), new StoryTween.EaseCompact.Impl(StoryTween.EaseCompact.Type.None).Calc(t));
                Assert.AreEqual(StoryTween.EaseFast.Reverse.Calc(t), new StoryTween.EaseCompact.Impl(StoryTween.EaseCompact.Type.Reverse).Calc(t));
                Assert.AreEqual(StoryTween.EaseFast.SineAcc.Calc(t), new StoryTween.EaseCompact.Impl(StoryTween.EaseCompact.Type.SineAcc).Calc(t));
                Assert.AreEqual(StoryTween.EaseFast.SineDec.Calc(t), new StoryTween.EaseCompact.Impl(StoryTween.EaseCompact.Type.SineDec).Calc(t));
                Assert.AreEqual(StoryTween.EaseFast.QuadAcc.Calc(t), new StoryTween.EaseCompact.Impl(StoryTween.EaseCompact.Type.QuadAcc).Calc(t));
                Assert.AreEqual(StoryTween.EaseFast.QuadDec.Calc(t), new StoryTween.EaseCompact.Impl(StoryTween.EaseCompact.Type.QuadDec).Calc(t));
                Assert.AreEqual(StoryTween.EaseFast.CubicAcc.Calc(t), new StoryTween.EaseCompact.Impl(StoryTween.EaseCompact.Type.CubicAcc).Calc(t));
                Assert.AreEqual(StoryTween.EaseFast.CubicDec.Calc(t), new StoryTween.EaseCompact.Impl(StoryTween.EaseCompact.Type.CubicDec).Calc(t));
                Assert.AreEqual(StoryTween.EaseFast.QuartAcc.Calc(t), new StoryTween.EaseCompact.Impl(StoryTween.EaseCompact.Type.QuartAcc).Calc(t));
                Assert.AreEqual(StoryTween.EaseFast.QuartDec.Calc(t), new StoryTween.EaseCompact.Impl(StoryTween.EaseCompact.Type.QuartDec).Calc(t));
                Assert.AreEqual(StoryTween.EaseFast.SqrtAcc.Calc(t), new StoryTween.EaseCompact.Impl(StoryTween.EaseCompact.Type.SqrtAcc).Calc(t));
                Assert.AreEqual(StoryTween.EaseFast.SqrtDec.Calc(t), new StoryTween.EaseCompact.Impl(StoryTween.EaseCompact.Type.SqrtDec).Calc(t));
                Assert.AreEqual(StoryTween.EaseFast.ExpoAcc.Calc(t), new StoryTween.EaseCompact.Impl(StoryTween.EaseCompact.Type.ExpoAcc).Calc(t));
                Assert.AreEqual(StoryTween.EaseFast.ExpoDec.Calc(t), new StoryTween.EaseCompact.Impl(StoryTween.EaseCompact.Type.ExpoDec).Calc(t));
                Assert.AreEqual(StoryTween.EaseFast.CircAcc.Calc(t), new StoryTween.EaseCompact.Impl(StoryTween.EaseCompact.Type.CircAcc).Calc(t));
                Assert.AreEqual(StoryTween.EaseFast.CircDec.Calc(t), new StoryTween.EaseCompact.Impl(StoryTween.EaseCompact.Type.CircDec).Calc(t));
                Assert.AreEqual(StoryTween.EaseFast.BackAcc.Calc(t), new StoryTween.EaseCompact.Impl(StoryTween.EaseCompact.Type.BackAcc).Calc(t));
                Assert.AreEqual(StoryTween.EaseFast.BackDec.Calc(t), new StoryTween.EaseCompact.Impl(StoryTween.EaseCompact.Type.BackDec).Calc(t));
                Assert.AreEqual(StoryTween.EaseFast.ElasticAcc.Calc(t), new StoryTween.EaseCompact.Impl(StoryTween.EaseCompact.Type.ElasticAcc).Calc(t));
                Assert.AreEqual(StoryTween.EaseFast.ElasticDec.Calc(t), new StoryTween.EaseCompact.Impl(StoryTween.EaseCompact.Type.ElasticDec).Calc(t));
                Assert.AreEqual(StoryTween.EaseFast.BounceAcc.Calc(t), new StoryTween.EaseCompact.Impl(StoryTween.EaseCompact.Type.BounceAcc).Calc(t));
                Assert.AreEqual(StoryTween.EaseFast.BounceDec.Calc(t), new StoryTween.EaseCompact.Impl(StoryTween.EaseCompact.Type.BounceDec).Calc(t));
            }

            // Reverse 以外の全プリセットは 0f -> 0f, 1f -> 1f となること
            foreach (StoryTween.EaseCompact.Type type in System.Enum.GetValues(typeof(StoryTween.EaseCompact.Type)))
            {
                var impl = new StoryTween.EaseCompact.Impl(type);
                if (type == StoryTween.EaseCompact.Type.Reverse)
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
            _ = StoryTween.Ease.SineDec.Stitch(StoryTween.Ease.SineAcc).Calc(0.5f);
            _ = StoryTween.Ease.SineAcc.Stitch(StoryTween.Ease.None).Stitch(StoryTween.Ease.SineDec).Calc(0.5f);
            _ = StoryTween.Ease.QuadAcc.Stitch(StoryTween.Ease.QuadDec).Stitch(StoryTween.Ease.SineAcc.Stitch(StoryTween.Ease.SineDec)).Calc(0.5f);
            _ = StoryTween.Ease.SineAcc.FromTo(10f, 20f).Fix().Calc(0.5f);
            _ = StoryTween.Ease.QuadAcc.Reverse().Calc(0.5f);
            _ = StoryTween.Ease.PowAcc(3f).Calc(0.5f);
            _ = StoryTween.Ease.PowDec(3f).Calc(0.5f);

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
                var stitch2 = StoryTween.Ease.SineDec.Stitch(StoryTween.Ease.SineAcc);
                s2Start = stitch2.Calc(0f);
                s2Mid = stitch2.Calc(0.5f);
                s2End = stitch2.Calc(1f);

                var stitch3 = StoryTween.Ease.SineAcc.Stitch(StoryTween.Ease.None).Stitch(StoryTween.Ease.SineDec);
                s3Start = stitch3.Calc(0f);
                s3End = stitch3.Calc(1f);

                var stitch4 = StoryTween.Ease.QuadAcc.Stitch(StoryTween.Ease.QuadDec).Stitch(StoryTween.Ease.SineAcc.Stitch(StoryTween.Ease.SineDec));
                s4Start = stitch4.Calc(0f);
                s4End = stitch4.Calc(1f);

                // 2. Fix のテスト（正規化）
                var fixEase = StoryTween.Ease.SineAcc.FromTo(10f, 20f).Fix();
                fixStart = fixEase.Calc(0f);
                fixEnd = fixEase.Calc(1f);

                // 3. Reverse と PowAcc / PowDec のテスト
                var reverseEase = StoryTween.Ease.QuadAcc.Reverse();
                revStart = reverseEase.Calc(0f);
                revEnd = reverseEase.Calc(1f);

                powAccMid = StoryTween.Ease.PowAcc(3f).Calc(0.5f);
                powDecMid = StoryTween.Ease.PowDec(3f).Calc(0.5f);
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
            task.Start(this.testTransform);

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
            Assert.IsFalse(tInterval.Start(deadTr), "破棄済みコンポーネントのInterval Tweenは開始即終了(false)するべき");
            Assert.IsFalse(tInterval.IsValid);

            var tImmediate = deadTr.TweenLocalPosition().To(Vector3.one).Interval(0f);
            Assert.IsFalse(tImmediate.Start(deadTr), "破棄済みコンポーネントのInterval(0f)も例外を出さず即終了するべき");
            Assert.IsFalse(tImmediate.IsValid);

            // 2. Speed 指定（タスク生成時の GetLength で MissingReferenceException が出ないこと）
            var start = StoryTween.GetStart();
            var initialStart = start;
            var tSpeed = deadTr.TweenLocalPosition().To(Vector3.one).Speed(10f, ref start);
            Assert.AreEqual(initialStart, start, "破棄済みコンポーネントではstart時刻も加算されないべき");
            Assert.IsFalse(tSpeed.Start(deadTr));
            Assert.IsFalse(tSpeed.IsValid);

            // 3. 生存している別オーナーを引数に渡した場合でも、対象コンポーネント自身が破棄済みなら安全に無効化されること
            var tWithAliveOwner = deadTr.TweenLocalPosition().To(Vector3.one).Speed(10f);
            Assert.IsFalse(tWithAliveOwner.Start(this.owner));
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
                await target.TweenLocalPosition().To(Vector3.one).Speed(10f).At(target);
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
            Assert.IsFalse(taskTo.Start(this.testTransform));
            Assert.IsFalse(taskTo.IsValid);
            Assert.AreEqual(Vector3.one, this.testTransform.localPosition);

            // 2. By 相対指定 + Interval(0f)（ワープせず現在値に加算されること）
            this.testTransform.localPosition = new Vector3(10f, 20f, 30f);
            var taskBy = this.testTransform.TweenLocalPosition().By(x: 5f, y: -3f).Interval(0f);
            Assert.IsFalse(taskBy.Start(this.testTransform));
            Assert.AreEqual(new Vector3(15f, 17f, 30f), this.testTransform.localPosition, "Interval(0f)でもByの相対加算が正確に適用されるべき");

            // 3. Ease.Reverse + Interval(0f)（ease.Calc(1f) == 0f が反映されること）
            this.testTransform.localPosition = new Vector3(10f, 0f, 0f);
            var taskRev = this.testTransform.TweenLocalPosition().To(x: 50f).Interval(0f, StoryTween.Ease.Reverse);
            Assert.IsFalse(taskRev.Start(this.testTransform));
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
            Assert.IsFalse(task.Start(this.testTransform));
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

            var stepper = new Stepper<SkipTimeSource>(5.0f, start);
            var isBusy = stepper.Step(ref updater, StoryTween.Ease.None);

            Assert.IsFalse(isBusy, "IsSkipがtrueの場合はintervalが1秒を超えていても1回で完了(false)するべき");
            Assert.AreEqual(1.0f, box.Value, "完了時に終点値(1f)が更新されているべき");
        }

        [UnityTest]
        public IEnumerator Tween_Stopにより手動でキャンセルした場合_その時点の値で更新が停止すること()
        {
            this.testTransform.localPosition = Vector3.zero;

            var task = this.testTransform.TweenLocalPosition().To(x: 100f).Interval(1f);
            task.Start(this.testTransform);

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
            task.Start(this.testTransform);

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
            intervalTask.Start(this.testTransform);

            while (intervalTask.IsValid) { yield return null; }

            Assert.IsTrue(Mathf.Abs(Mathf.DeltaAngle(135f, this.testTransform.localEulerAngles.y)) < 0.1f,
                $"Quaternionの相対回転(By)が正しく乗算されているべき（実測: {this.testTransform.localEulerAngles.y}）");

            // 2. By + Speed での回転角距離計算 (45度 / 450度毎秒 = 0.1秒。旧バグの180度固定なら0.4秒かかる)
            this.testTransform.localRotation = Quaternion.Euler(0f, 30f, 0f);
            var delta45 = Quaternion.Euler(0f, 45f, 0f);
            var start = StoryTween.GetStart();
            var expectedEnd = start + 0.1;

            var startTime = Time.time;
            var speedTask = this.testTransform.TweenLocalRotation().By(delta45).Speed(450f, ref start);

            Assert.AreEqual(expectedEnd, start, 0.001, "Quaternion.By.Speedでref startが45度分の所要時間(0.1秒)だけ進んでいるべき");

            speedTask.Start(this.testTransform);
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
            task.Start(this.testTransform);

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
            taskX.Start(this.testTransform);
            taskY.Start(this.testTransform);

            while (taskX.IsValid || taskY.IsValid) { yield return null; }
            Assert.AreEqual(new Vector3(10f, 20f, 3f), this.testTransform.localPosition);

            // 2. Color の部分成分補間と Set
            var spriteRenderer = this.testObj.AddComponent<SpriteRenderer>();
            spriteRenderer.color = new Color(1f, 0f, 0f, 1f);
            var colorTask = spriteRenderer.TweenColor().To(a: 0.5f).Interval(0.08f);
            colorTask.Start(spriteRenderer);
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
                v2Task.Start(rt);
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
            rectTask.Start(this.testTransform);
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
                var directTask = StoryTween.CreateUnscaled(0.08f, box, static (b, now) => b.Value = now);
                moverTask.Start(this.testTransform);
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
            var zeroIntervalTask = StoryTween.Create(0f, box, static (b, now) => b.Value = now, StoryTween.Ease.Reverse);
            Assert.IsFalse(zeroIntervalTask.Start(this.owner));
            Assert.AreEqual(0f, box.Value, "interval=0かつEase.Reverse時は0fが即適用されるべき");

            // 2. speed = 0f は即座に from 値を適用して完了
            var zeroSpeedTask = StoryTween.Create(15f, 99f, 0f, box, static (b, now) => b.Value = now);
            Assert.IsFalse(zeroSpeedTask.Start(this.owner));
            Assert.AreEqual(15f, box.Value, "speed=0時はfrom値(15f)が即適用されるべき");

            // 3. 通常進行
            var from = 1f;
            var to = 3f;
            this.testTransform.localPosition = Vector3.zero;

            var task = StoryTween.Create(from, to, 100f, this.testTransform, static (self, now) => self.localPosition = new(now, 0f, 0f));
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

            var baseStart = StoryTween.GetStart();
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
                    await this.testTransform.TweenLocalPosition().To(Vector3.one).Interval(0.04f).At(this.testTransform);
                }
                isCompleted = true;
            }
        }

        // ------------------------------------------------------------------------
        // 追加キャリア・イージング修飾チェイン・Tween差し替えのテスト
        // ------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Tween_UIとAudioとTMPの各プロパティキャリアが正常に補間されること()
        {
            var canvasGroup = this.testObj.AddComponent<CanvasGroup>();
            canvasGroup.alpha = 0f;

            var image = this.testObj.AddComponent<Image>();
            image.fillAmount = 0f;

            var slider = this.testObj.AddComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 10f;
            slider.value = 0f;

            var audioSource = this.testObj.AddComponent<AudioSource>();
            audioSource.volume = 0f;
            audioSource.pitch = 1f;

            var tmpObj = new GameObject("TMPTarget", typeof(TextMeshProUGUI));
            try
            {
                var tmp = tmpObj.GetComponent<TextMeshProUGUI>();
                tmp.maxVisibleCharacters = 0;

                var t1 = canvasGroup.TweenAlpha().To(0.8f).Interval(0.05f);
                var t2 = image.TweenFillAmount().To(0.75f).Interval(0.05f);
                var t3 = slider.TweenValue().To(6.5f).Interval(0.05f);
                var t4 = audioSource.TweenVolume().To(0.5f).Interval(0.05f);
                var t5 = audioSource.TweenPitch().To(1.5f).Interval(0.05f);
                var t6 = tmp.TweenMaxVisibleCharacters().To(12f).Interval(0.05f);

                var combined = t1.With(t2, t3, t4, t5, t6);
                combined.Start(this.owner);

                while (combined.IsValid) { yield return null; }

                Assert.AreEqual(0.8f, canvasGroup.alpha, 0.001f);
                Assert.AreEqual(0.75f, image.fillAmount, 0.001f);
                Assert.AreEqual(6.5f, slider.value, 0.001f);
                Assert.AreEqual(0.5f, audioSource.volume, 0.001f);
                Assert.AreEqual(1.5f, audioSource.pitch, 0.001f);
                Assert.AreEqual(12, tmp.maxVisibleCharacters);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tmpObj);
            }

            Utils.LogGCAlloc();
        }

        [Test]
        public void Ease_修飾チェインおよびFromToとゼロ幅Fixのエラーハンドリングが機能すること()
        {
            // 1. イージング修飾チェイン（SineAcc -> QuadDec）
            var chained = StoryTween.Ease.SineAcc.QuadDec();
            Assert.AreEqual(0f, chained.Calc(0f), 0.0001f);
            Assert.AreEqual(0.5f, chained.Calc(0.5f), 0.0001f);
            Assert.AreEqual(1f, chained.Calc(1f), 0.0001f);

            // 2. FromTo による出力レンジリマップ
            var remapped = StoryTween.Ease.FromTo(2f, 6f);
            Assert.AreEqual(2f, remapped.Calc(0f), 0.0001f);
            Assert.AreEqual(4f, remapped.Calc(0.5f), 0.0001f);
            Assert.AreEqual(6f, remapped.Calc(1f), 0.0001f);

            // 3. 始点と終点が同じで途中が盛り上がるカーブの Fix() はエラーログを出しつつ有限値（NaN / Infinity 回避）を返すこと
#if (OMOCHAYA_DEBUG || UNITY_EDITOR) && !OMOCHAYA_NO_DEBUG
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex(
                System.Text.RegularExpressions.Regex.Escape(Messages.Exceptions.CannotNormalizeEase)));
#endif
            var bellCurve = new AnimationCurve(
                new Keyframe(0f, 0f),
                new Keyframe(0.5f, 1f),
                new Keyframe(1f, 0f));
            var degenerateFix = bellCurve.ToEase().Fix();
            var val = degenerateFix.Calc(0.5f);
            Assert.IsTrue(float.IsFinite(val), $"始点==終点のFixでも有限値であるべき（実測: {val}）");

        }

        [UnityTest]
        public IEnumerator Tween_Start拡張メソッドによる差し替えで旧Tweenが停止し新Tweenへ滑らかに移行すること()
        {
            this.testTransform.localPosition = Vector3.zero;
            Story.Task current = default;

            current.Start(this.testTransform, this.testTransform.TweenLocalPosition().To(x: 100f).Interval(1.0f));
            yield return null;
            yield return null;

            var midX = this.testTransform.localPosition.x;
            Assert.IsTrue(midX > 0f && midX < 100f);

            // 途中で新しい目標値(x: 40f)へ差し替え
            current.Start(this.testTransform, this.testTransform.TweenLocalPosition().To(x: 40f).Interval(0.05f));

            while (current.IsValid) { yield return null; }

            Assert.AreEqual(40f, this.testTransform.localPosition.x, 0.001f, "差し替え後の最終目標値で完了するべき");
            Utils.LogGCAlloc();
        }

        struct StatefulUpdater : StoryTween.IUpdater
        {
            public readonly FloatBox Box;
            public int CallCount;

            public StatefulUpdater(FloatBox box)
            {
                this.Box = box;
                this.CallCount = 0;
            }

            public void Update(float now)
            {
                this.CallCount++;
                this.Box.Value = this.CallCount;
            }
        }

        [UnityTest]
        public IEnumerator Tween_CreateおよびCreateUnscaledのSpeed_ref_start版が正しく補間しstartを加算すること()
        {
            // 1. Scaled
            var box = new FloatBox { Value = 0f };
            var start = StoryTween.GetStart();
            var expectedEnd = start + 0.1;

            var scaledTask = StoryTween.Create(1f, 3f, 20f, box, static (b, v) => b.Value = v, StoryTween.Ease.None, ref start);
            Assert.AreEqual(expectedEnd, start, 0.001, "Create Speed(ref start) で所要時間0.1秒分が進むべき");

            scaledTask.Start(this.owner);
            while (scaledTask.IsValid) { yield return null; }
            Assert.AreEqual(3f, box.Value, 0.001f);

            // 2. Unscaled（TimeScale=0 下でも動作すること）
            var originalTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            try
            {
                var unscaledBox = new FloatBox { Value = 0f };
                var uStart = StoryTween.GetUnscaledStart();
                var uExpectedEnd = uStart + 0.1;

                var unscaledTask = StoryTween.CreateUnscaled(10f, 30f, 200f, unscaledBox, static (b, v) => b.Value = v, StoryTween.Ease.None, ref uStart);
                Assert.AreEqual(uExpectedEnd, uStart, 0.001, "CreateUnscaled Speed(ref start) で所要時間0.1秒分が進むべき");

                unscaledTask.Start(this.owner);
                var begin = Time.realtimeSinceStartup;
                while (unscaledTask.IsValid && Time.realtimeSinceStartup - begin < 1.0f) { yield return null; }

                Assert.IsFalse(unscaledTask.IsValid);
                Assert.AreEqual(30f, unscaledBox.Value, 0.001f);
            }
            finally
            {
                Time.timeScale = originalTimeScale;
            }

            Utils.LogGCAlloc();
        }

        [UnityTest]
        public IEnumerator Tween_非readonlyなIUpdater構造体の内部状態がフレーム間で維持されること()
        {
            var box = new FloatBox { Value = 0f };
            var updater = new StatefulUpdater(box);

            var task = StoryTween.Create(0.08f, updater);
            task.Start(this.owner);

            while (task.IsValid) { yield return null; }

            Assert.GreaterOrEqual(box.Value, 2f, $"ref渡しにより複数フレームにわたってCallCountが蓄積されるべき（実測: {box.Value}）");
            Utils.LogGCAlloc();
        }

        [UnityTest]
        public IEnumerator Tween_極小speed指定でもInfinity化せず即座に完了すること()
        {
            var box = new FloatBox { Value = -1f };
            var start = StoryTween.GetStart();

            // 1. StoryTween.Create
            var directTask = StoryTween.Create(0f, 10f, 1e-40f, box, static (b, v) => b.Value = v, StoryTween.Ease.None, ref start);
            Assert.IsTrue(double.IsFinite(start), "ref start が Infinity になってはいけない");
            Assert.IsFalse(directTask.Start(this.owner), "極小speedはオーバーフロー回避で即完了すべき");
            Assert.IsFalse(directTask.IsValid);

            // 2. Mover.Speed
            this.testTransform.localPosition = Vector3.zero;
            var moverTask = this.testTransform.TweenLocalPosition().To(Vector3.one * 10f).Speed(1e-40f);
            Assert.IsFalse(moverTask.Start(this.testTransform), "Mover.Speed でも極小speedは即完了すべき");
            Assert.IsFalse(moverTask.IsValid);

            Utils.LogGCAlloc();
            yield return null;
        }

        [Test]
        public void Ease_Stitchで傾きが相反する組み合わせはエラーログを出し安全な値を返すこと()
        {
#if (OMOCHAYA_DEBUG || UNITY_EDITOR) && !OMOCHAYA_NO_DEBUG
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex(
                System.Text.RegularExpressions.Regex.Escape(Messages.Exceptions.CannotStitchEase)));
#endif
            var invalidStitch = StoryTween.Ease.QuadAcc.Stitch(StoryTween.Ease.Reverse);
            var val = invalidStitch.Calc(0.5f);
            Assert.IsTrue(float.IsFinite(val));
            Assert.IsTrue(val >= 0f && val <= 1f, $"weight暴発による範囲外値になってはいけない（実測: {val}）");
        }

        [UnityTest]
        public IEnumerator Tween_遅延起動および未来ref_start待機時に誤警告が出ないこと()
        {
            var warnings = new System.Collections.Generic.List<string>();
            void OnLog(string condition, string stackTrace, LogType type)
            {
                if (type == LogType.Warning) { warnings.Add(condition); }
            }

            Application.logMessageReceived += OnLog;
            try
            {
                this.testTransform.localPosition = Vector3.zero;

                // 1. ref start なしの Then 連結（遅延起動）
                var t1 = this.testTransform.TweenLocalPosition().To(x: 5f).Interval(0.05f);
                var t2 = this.testTransform.TweenLocalPosition().To(x: 10f).Interval(0.05f);
                var chain = t1.Then(t2);
                chain.Start(this.owner);
                while (chain.IsValid) { yield return null; }
                Assert.AreEqual(10f, this.testTransform.localPosition.x, 0.001f);

                // 2. 未来の ref start による待機
                var futureStart = StoryTween.GetStart() + 0.1;
                var futureTask = this.testTransform.TweenLocalPosition().To(x: 20f).Interval(0.05f, ref futureStart);
                futureTask.Start(this.owner);
                var begin = Time.time;
                while (futureTask.IsValid && Time.time - begin < 1.0f) { yield return null; }
                Assert.AreEqual(20f, this.testTransform.localPosition.x, 0.001f);
            }
            finally
            {
                Application.logMessageReceived -= OnLog;
            }

            Assert.AreEqual(0, warnings.Count, $"予期しない警告が発生しました:\n{string.Join("\n", warnings)}");
            Utils.LogGCAlloc();
        }

        [Test]
        public void Tween_StoryQuaternionSetおよびEase加工拡張がEaseFastと一致すること()
        {
            // 1. StoryQuaternion.Set
            this.testTransform.localRotation = Quaternion.identity;
            var targetRot = Quaternion.Euler(0f, 90f, 0f);
            this.testTransform.TweenLocalRotation().Set(targetRot);
            Assert.IsTrue(Mathf.Abs(Mathf.DeltaAngle(90f, this.testTransform.localEulerAngles.y)) < 0.1f);

            // 2. Ease 加工拡張（OMOCHAYA_TWEEN_EASE_COMPACT の有無を問わず EaseFast と一致すること）
            float[] samples = { 0f, 0.2f, 0.5f, 0.8f, 1f };
            foreach (var t in samples)
            {
                Assert.AreEqual(StoryTween.EaseFast.SineAcc.Calc(t), StoryTween.Ease.None.SineAcc().Calc(t));
                Assert.AreEqual(StoryTween.EaseFast.SineDec.Calc(t), StoryTween.Ease.None.SineDec().Calc(t));
                Assert.AreEqual(StoryTween.EaseFast.QuadAcc.Calc(t), StoryTween.Ease.None.QuadAcc().Calc(t));
                Assert.AreEqual(StoryTween.EaseFast.QuadDec.Calc(t), StoryTween.Ease.None.QuadDec().Calc(t));
                Assert.AreEqual(StoryTween.EaseFast.CubicAcc.Calc(t), StoryTween.Ease.None.CubicAcc().Calc(t));
                Assert.AreEqual(StoryTween.EaseFast.CubicDec.Calc(t), StoryTween.Ease.None.CubicDec().Calc(t));
                Assert.AreEqual(StoryTween.EaseFast.QuartAcc.Calc(t), StoryTween.Ease.None.QuartAcc().Calc(t));
                Assert.AreEqual(StoryTween.EaseFast.QuartDec.Calc(t), StoryTween.Ease.None.QuartDec().Calc(t));
                Assert.AreEqual(StoryTween.EaseFast.SqrtAcc.Calc(t), StoryTween.Ease.None.SqrtAcc().Calc(t));
                Assert.AreEqual(StoryTween.EaseFast.SqrtDec.Calc(t), StoryTween.Ease.None.SqrtDec().Calc(t));
                Assert.AreEqual(StoryTween.EaseFast.ExpoAcc.Calc(t), StoryTween.Ease.None.ExpoAcc().Calc(t));
                Assert.AreEqual(StoryTween.EaseFast.ExpoDec.Calc(t), StoryTween.Ease.None.ExpoDec().Calc(t));
                Assert.AreEqual(StoryTween.EaseFast.CircAcc.Calc(t), StoryTween.Ease.None.CircAcc().Calc(t));
                Assert.AreEqual(StoryTween.EaseFast.CircDec.Calc(t), StoryTween.Ease.None.CircDec().Calc(t));
                Assert.AreEqual(StoryTween.EaseFast.BackAcc.Calc(t), StoryTween.Ease.None.BackAcc().Calc(t));
                Assert.AreEqual(StoryTween.EaseFast.BackDec.Calc(t), StoryTween.Ease.None.BackDec().Calc(t));
                Assert.AreEqual(StoryTween.EaseFast.ElasticAcc.Calc(t), StoryTween.Ease.None.ElasticAcc().Calc(t));
                Assert.AreEqual(StoryTween.EaseFast.ElasticDec.Calc(t), StoryTween.Ease.None.ElasticDec().Calc(t));
                Assert.AreEqual(StoryTween.EaseFast.BounceAcc.Calc(t), StoryTween.Ease.None.BounceAcc().Calc(t));
                Assert.AreEqual(StoryTween.EaseFast.BounceDec.Calc(t), StoryTween.Ease.None.BounceDec().Calc(t));
                Assert.AreEqual(StoryTween.Ease.PowAcc(3f).Calc(t), StoryTween.Ease.None.PowAcc(3f).Calc(t));
                Assert.AreEqual(StoryTween.Ease.PowDec(3f).Calc(t), StoryTween.Ease.None.PowDec(3f).Calc(t));
            }
        }

    }
}
