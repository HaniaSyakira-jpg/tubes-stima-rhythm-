using System;
using System.Drawing;
using Robocode.TankRoyale.BotApi;
using Robocode.TankRoyale.BotApi.Events;

public class RhythmBot : Bot
{
    private readonly Random rng = new Random();

    private EnemyData target = null;

    private int moveDir = 1;
    private int lastFlipTurn = 0;
    private int lastScanTurn = 0;
    private int lastHitByBulletTurn = -999;
    private int lastWallHitTurn = -999;

    // Tambahan agar tembakan tidak terlalu spam saat energi mulai turun
    private int lastFireTurn = -999;

    // Tambahan untuk mode ramean
    private int lastRadarSweepTurn = -999;
    private int panicMoveUntil = -999;
    private int hitStreak = 0;

    private double lastEnemyEnergy = 100;
    private bool enemyJustFired = false;

    // Tambahan untuk akurasi tembakan
    private double lastAimBearing = 999;

    private const double WALL_MARGIN = 85;
    private const double IDEAL_DISTANCE = 320;
    private const double CLOSE_DISTANCE = 170;
    private const double FAR_DISTANCE = 560;

    static void Main(string[] args)
    {
        new RhythmBot().Start();
    }

    RhythmBot() : base(BotInfo.FromFile("RhythmBot.json")) { }

    public override void Run()
    {
        SetupBot();

        while (IsRunning)
        {
            if (NeedWideRadarScan())
            {
                DoWideRadarScan();
                DoSafeSearchingMovement();
            }
            else
            {
                DoRadarLock(target);
                DoPredictiveGun(target);
                DoFireControl(target);
                DoDuelMovement(target);
            }

            Go();
        }
    }

    private void SetupBot()
    {
        BodyColor = Color.DarkSlateBlue;
        TurretColor = Color.MidnightBlue;
        RadarColor = Color.Red;
        BulletColor = Color.OrangeRed;
        ScanColor = Color.Red;

        AdjustGunForBodyTurn = true;
        AdjustRadarForGunTurn = true;
    }

    private bool NeedWideRadarScan()
    {
        return target == null || TurnNumber - lastScanTurn > 30;
    }

    private void DoWideRadarScan()
    {
        target = null;
        SetTurnRadarRight(360);
    }

    private void DoSafeSearchingMovement()
    {
        if (IsNearWall())
        {
            moveDir *= -1;
            SetBack(120);
            SetTurnLeft(80 * moveDir);
            return;
        }

        SetTurnLeft(25 * moveDir);
        SetForward(90);
    }

    public override void OnScannedBot(ScannedBotEvent e)
    {
        double scannedDistance = DistanceTo(e.X, e.Y);

        if (target == null)
        {
            UpdateTarget(e);
            Rescan();
            return;
        }

        double currentTargetDistance = Dist(X, Y, target.X, target.Y);

        bool sameTarget = e.ScannedBotId == target.Id;
        bool targetLost = TurnNumber - lastScanTurn > 25;
        bool enemyCloser = scannedDistance < currentTargetDistance - 80;
        bool enemyWeak = e.Energy < target.Energy - 12;
        bool panicMode = TurnNumber < panicMoveUntil;

        if (sameTarget || targetLost || enemyCloser || enemyWeak || panicMode)
        {
            UpdateTarget(e);
        }

        Rescan();
    }

    private void UpdateTarget(ScannedBotEvent e)
    {
        if (target == null)
        {
            target = new EnemyData();
            target.Id = e.ScannedBotId;
        }

        target.Id = e.ScannedBotId;
        target.X = e.X;
        target.Y = e.Y;
        target.Energy = e.Energy;
        target.Speed = e.Speed;
        target.Direction = e.Direction;
        target.LastSeenTurn = TurnNumber;

        double energyDrop = lastEnemyEnergy - e.Energy;

        enemyJustFired = energyDrop > 0.1 && energyDrop <= 3.0;

        if (enemyJustFired)
        {
            moveDir *= -1;
            lastFlipTurn = TurnNumber;
        }

        lastEnemyEnergy = e.Energy;
        lastScanTurn = TurnNumber;

        if (TurnNumber > panicMoveUntil)
        {
            hitStreak = 0;
        }
    }

    private void DoRadarLock(EnemyData enemy)
    {
        // Mode ramean: radar sesekali nyapu 360 derajat
        // supaya bot tidak cuma fokus ke satu arah.
        if (TurnNumber - lastRadarSweepTurn > 18)
        {
            SetTurnRadarRight(360);
            lastRadarSweepTurn = TurnNumber;
            return;
        }

        double radarBearing = RadarBearingTo(enemy.X, enemy.Y);

        // Setelah sweep, radar tetap lock ke target utama.
        SetTurnRadarLeft(radarBearing * 2.5);
    }

    private void DoPredictiveGun(EnemyData enemy)
    {
        double distance = Dist(X, Y, enemy.X, enemy.Y);
        double firePower = ChooseFirePower(distance, enemy.Energy);

        AimResult aim = CalculateBetterAim(enemy, firePower);

        lastAimBearing = aim.GunBearing;

        SetTurnGunLeft(aim.GunBearing);
    }

    private void DoFireControl(EnemyData enemy)
    {
        double distance = Dist(X, Y, enemy.X, enemy.Y);
        double firePower = ChooseFirePower(distance, enemy.Energy);

        if (GunHeat > 0)
            return;

        if (Energy <= 8)
            return;

        double tolerance;

        if (distance < 180)
            tolerance = 16;
        else if (distance < 350)
            tolerance = 8;
        else if (distance < 550)
            tolerance = 5;
        else
            tolerance = 3;

        if (Math.Abs(lastAimBearing) > tolerance)
            return;

        if (Energy < 35 && TurnNumber - lastFireTurn < 4)
            return;

        if (Energy < 20 && firePower > 1.1)
            firePower = 1.1;

        Fire(firePower);
        lastFireTurn = TurnNumber;
    }

    private AimResult CalculateBetterAim(EnemyData enemy, double firePower)
    {
        double bulletSpeed = 20 - (3 * firePower);

        double predictedX = enemy.X;
        double predictedY = enemy.Y;

        double enemyRad = ToRad(enemy.Direction);

        for (int i = 0; i < 25; i++)
        {
            double distance = Dist(X, Y, predictedX, predictedY);
            double time = distance / bulletSpeed;

            predictedX = enemy.X + Math.Cos(enemyRad) * enemy.Speed * time;
            predictedY = enemy.Y + Math.Sin(enemyRad) * enemy.Speed * time;

            predictedX = Clamp(predictedX, 40, ArenaWidth - 40);
            predictedY = Clamp(predictedY, 40, ArenaHeight - 40);
        }

        double gunBearing = GunBearingTo(predictedX, predictedY);

        return new AimResult
        {
            X = predictedX,
            Y = predictedY,
            GunBearing = gunBearing
        };
    }

    private double ChooseFirePower(double distance, double enemyEnergy)
    {
        if (enemyEnergy <= 2)
            return 0.4;

        if (enemyEnergy <= 6)
            return 0.8;

        if (enemyEnergy <= 10)
            return 1.0;

        if (Energy < 18)
            return 0.7;

        if (Energy < 30)
        {
            if (distance < 220)
                return 1.2;

            if (distance < 450)
                return 0.9;

            return 0.6;
        }

        if (distance < 150 && Energy > 45)
            return 2.4;

        if (distance < 300 && Energy > 35)
            return 1.8;

        if (distance < 500)
            return 1.3;

        if (distance < 700)
            return 0.9;

        return 0.6;
    }

    private void DoDuelMovement(EnemyData enemy)
    {
        double distanceToEnemy = Dist(X, Y, enemy.X, enemy.Y);
        double absBearing = AbsBearing(X, Y, enemy.X, enemy.Y);

        if (IsNearWall())
        {
            DoWallEscape();
            return;
        }

        if (TurnNumber < panicMoveUntil)
        {
            DoPanicMovement(enemy);
            return;
        }

        if (enemyJustFired && TurnNumber - lastFlipTurn > 6)
        {
            moveDir *= -1;
            lastFlipTurn = TurnNumber;
        }

        if (distanceToEnemy < CLOSE_DISTANCE && TurnNumber - lastFlipTurn > 8)
        {
            moveDir *= -1;
            lastFlipTurn = TurnNumber;
        }

        if (TurnNumber - lastFlipTurn > 35 && rng.NextDouble() < 0.045)
        {
            moveDir *= -1;
            lastFlipTurn = TurnNumber;
        }

        double moveAngle = absBearing + 90 * moveDir;

        if (distanceToEnemy < IDEAL_DISTANCE)
        {
            moveAngle += 25 * moveDir;
        }
        else if (distanceToEnemy > FAR_DISTANCE)
        {
            moveAngle -= 35 * moveDir;
        }

        moveAngle += rng.NextDouble() * 18 - 9;
        moveAngle = WallSmooth(moveAngle);

        double moveDistance = CalculateMoveDistance(distanceToEnemy);

        double tx = X + Math.Cos(ToRad(moveAngle)) * moveDistance;
        double ty = Y + Math.Sin(ToRad(moveAngle)) * moveDistance;

        tx = Clamp(tx, WALL_MARGIN, ArenaWidth - WALL_MARGIN);
        ty = Clamp(ty, WALL_MARGIN, ArenaHeight - WALL_MARGIN);

        MoveToPoint(tx, ty);

        ApplyRandomVelocity();
    }

    private void DoPanicMovement(EnemyData enemy)
    {
        double enemyBearing = AbsBearing(X, Y, enemy.X, enemy.Y);

        double panicAngle = enemyBearing + 120 * moveDir;
        panicAngle += rng.NextDouble() * 40 - 20;
        panicAngle = WallSmooth(panicAngle);

        double tx = X + Math.Cos(ToRad(panicAngle)) * 190;
        double ty = Y + Math.Sin(ToRad(panicAngle)) * 190;

        tx = Clamp(tx, WALL_MARGIN, ArenaWidth - WALL_MARGIN);
        ty = Clamp(ty, WALL_MARGIN, ArenaHeight - WALL_MARGIN);

        MoveToPoint(tx, ty);
        MaxSpeed = 8;
    }

    private double CalculateMoveDistance(double enemyDistance)
    {
        if (enemyDistance < CLOSE_DISTANCE)
            return 180;

        if (enemyDistance > FAR_DISTANCE)
            return 150;

        return 140;
    }

    private void MoveToPoint(double tx, double ty)
    {
        double bearing = BearingTo(tx, ty);

        if (Math.Abs(bearing) < 90)
        {
            SetTurnLeft(bearing);
            SetForward(160);
        }
        else
        {
            SetTurnLeft(NormRel(bearing + 180));
            SetBack(160);
        }
    }

    private void ApplyRandomVelocity()
    {
        if (rng.NextDouble() < 0.08)
        {
            MaxSpeed = 4 + rng.NextDouble() * 4;
        }
        else
        {
            MaxSpeed = 8;
        }
    }

    private void DoWallEscape()
    {
        if (TurnNumber - lastWallHitTurn < 5)
        {
            SetBack(150);
            SetTurnLeft(90 * moveDir);
            return;
        }

        moveDir *= -1;

        double centerX = ArenaWidth / 2;
        double centerY = ArenaHeight / 2;

        double bearingToCenter = BearingTo(centerX, centerY);

        SetTurnLeft(bearingToCenter);
        SetForward(180);
    }

    public override void OnHitByBullet(HitByBulletEvent e)
    {
        lastHitByBulletTurn = TurnNumber;

        hitStreak++;
        panicMoveUntil = TurnNumber + 20;

        moveDir *= -1;
        lastFlipTurn = TurnNumber;

        // Saat ditembak di mode ramean,
        // bot langsung reset target dan radar nyari musuh lagi.
        target = null;
        lastScanTurn = -999;
        lastRadarSweepTurn = -999;

        SetTurnRadarRight(360);

        SetTurnLeft(110 * moveDir);

        if (hitStreak % 2 == 0)
            SetBack(190);
        else
            SetForward(190);

        MaxSpeed = 8;
    }

    public override void OnHitWall(HitWallEvent e)
    {
        lastWallHitTurn = TurnNumber;

        moveDir *= -1;
        lastFlipTurn = TurnNumber;

        SetBack(170);
        SetTurnLeft(100 * moveDir);
    }

    public override void OnHitBot(HitBotEvent e)
    {
        moveDir *= -1;
        lastFlipTurn = TurnNumber;

        double gunBearing = GunBearingTo(e.X, e.Y);
        SetTurnGunLeft(gunBearing);

        if (GunHeat == 0 && Energy > 18)
        {
            double hitFirePower;

            if (Energy > 45)
                hitFirePower = 2.4;
            else if (Energy > 30)
                hitFirePower = 1.8;
            else
                hitFirePower = 1.0;

            Fire(hitFirePower);
            lastFireTurn = TurnNumber;
        }

        SetBack(160);
        SetTurnLeft(90 * moveDir);
    }

    private bool IsNearWall()
    {
        return X < WALL_MARGIN ||
               X > ArenaWidth - WALL_MARGIN ||
               Y < WALL_MARGIN ||
               Y > ArenaHeight - WALL_MARGIN;
    }

    private double WallSmooth(double angle)
    {
        double testDistance = 130;

        for (int i = 0; i < 30; i++)
        {
            double testX = X + Math.Cos(ToRad(angle)) * testDistance;
            double testY = Y + Math.Sin(ToRad(angle)) * testDistance;

            bool safe =
                testX > WALL_MARGIN &&
                testX < ArenaWidth - WALL_MARGIN &&
                testY > WALL_MARGIN &&
                testY < ArenaHeight - WALL_MARGIN;

            if (safe)
                return angle;

            angle += 10 * moveDir;
        }

        return angle;
    }

    private double AbsBearing(double x1, double y1, double x2, double y2)
    {
        return ToDeg(Math.Atan2(y2 - y1, x2 - x1));
    }

    private double BearingTo(double x, double y)
    {
        double angle = AbsBearing(X, Y, x, y);
        return NormRel(angle - Direction);
    }

    private double Dist(double x1, double y1, double x2, double y2)
    {
        double dx = x2 - x1;
        double dy = y2 - y1;

        return Math.Sqrt(dx * dx + dy * dy);
    }

    private double ToRad(double degree)
    {
        return degree * Math.PI / 180.0;
    }

    private double ToDeg(double radian)
    {
        return radian * 180.0 / Math.PI;
    }

    private double NormRel(double angle)
    {
        while (angle > 180)
            angle -= 360;

        while (angle < -180)
            angle += 360;

        return angle;
    }

    private double Clamp(double value, double min, double max)
    {
        return Math.Max(min, Math.Min(max, value));
    }

    private class EnemyData
    {
        public int Id;
        public double X;
        public double Y;
        public double Energy;
        public double Speed;
        public double Direction;
        public int LastSeenTurn;
    }

    private class AimResult
    {
        public double X;
        public double Y;
        public double GunBearing;
    }
}