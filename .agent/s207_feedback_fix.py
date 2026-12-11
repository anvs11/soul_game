from pathlib import Path
root=Path(__file__).resolve().parent.parent
base=root/'Game/Assets/_Game'
plan=root/'Game/Docs/Plans/S2_07_ROUTE_PLAN.md'
plan.write_text(plan.read_text(encoding='utf-8')+'''

## Ручная обратная связь — направление удара и оставшиеся метки

15 ноября пользователь увидел невзорвавшуюся бочку после зачистки и белые предметы на местах зомби. Источник белых предметов — созданные Stage2MixedScene дочерние GunMarkL/R и JumpMark: Die скрывал только root SpriteRenderer. WeaponController сохранял hasAimedAtTarget навсегда, поэтому движение после смерти цели не меняло направление удара; прямые DamagePacket-тесты бочки этого не покрывали.

Минимальная правка: после смерти прыгуна/стрелка выключать все дочерние SpriteRenderer. При отсутствии доступной цели направление оружия следует последнему ненулевому движению; стоя на месте герой сохраняет последнее направление, живая видимая цель по-прежнему имеет приоритет. Бочка не добавляется в реестр целей/счётчик, автоматический выбор бочки и добыча не вводятся. Проверить настоящий WeaponController/ActorMotor в сцене из Bootstrap: выбрать живого врага справа, убить, развернуться вниз к бочке, ударить ножом либо выстрелить, получить один взрыв/самоповреждение. Отдельно смерть стрелка/прыгуна скрывает все маркеры, повторное enable не возвращает их. Unity закрыта пользователем; исходные сцены/prefab и контракт сохраняются. После новых сценариев выполнить полный PlayMode и сохранить XML, EditMode повторять только при необходимости.

- [ ] Исправить направление и исчезновение дочерних спрайтов; пройти новые сценарии и регрессии, обновить передачу/статус и локальную фиксацию.
''',encoding='utf-8')
def edit(name,old,new):
 p=base/name;s=p.read_text(encoding='utf-8');assert old in s,name;p.write_text(s.replace(old,new,1),encoding='utf-8')
edit('Scripts/Combat/WeaponController.cs','        private bool hasAimedAtTarget;\n','')
edit('Scripts/Combat/WeaponController.cs','{ aim = offset.normalized; hasAimedAtTarget = true; }','{ aim = offset.normalized; }')
edit('Scripts/Combat/WeaponController.cs','else if (!hasAimedAtTarget && command.Move.sqrMagnitude > .0001f)', 'else if (command.Move.sqrMagnitude > .0001f)')
edit('Scripts/AI/JumpingEnemy.cs','if(skin!=null)skin.enabled=false;Unregister();Died?.Invoke();','foreach(var renderer in GetComponentsInChildren<SpriteRenderer>(true))renderer.enabled=false;\n            Unregister();Died?.Invoke();')
edit('Scripts/AI/ShootingEnemy.cs','if(skin!=null)skin.enabled=false;Died?.Invoke();','foreach(var renderer in GetComponentsInChildren<SpriteRenderer>(true))renderer.enabled=false;\n            Died?.Invoke();')
edit('Tests/PlayMode/Stage2RouteIntegrationTests.cs','        private static void AssertContext()', '''        [UnityTest] public IEnumerator DefeatedVariantsHideAllVisualMarkers()
        {
            foreach(var name in new[]{"HiddenZombie","FarZombie"})
            {
                var actor=GameObject.Find(name);
                var renderers=actor.GetComponentsInChildren<SpriteRenderer>(true);
                Assert.That(renderers.Length,Is.GreaterThan(1),"Real scene must include child marks");
                actor.GetComponent<DamageReceiver>().ApplyDamage(new DamagePacket(-1,1000));
                foreach(var renderer in renderers)Assert.That(renderer.enabled,Is.False,"Death left a visible mark: "+renderer.name);
                var behaviour=name=="HiddenZombie" ? (MonoBehaviour)actor.GetComponent<JumpingEnemy>() : actor.GetComponent<ShootingEnemy>();
                behaviour.enabled=false;behaviour.enabled=true;
                foreach(var renderer in actor.GetComponentsInChildren<SpriteRenderer>(true))Assert.That(renderer.enabled,Is.False);
            }
            Assert.That(arena.RemainingEnemies,Is.EqualTo(1));yield return null;
        }
        [UnityTest] public IEnumerator AfterTargetDeathMovementAimsKnifeIntoActualBarrel() => AttackBarrelAfterTargetDeath(true);
        [UnityTest] public IEnumerator AfterTargetDeathMovementAimsBulletIntoActualBarrel() => AttackBarrelAfterTargetDeath(false);
        private IEnumerator AttackBarrelAfterTargetDeath(bool melee)
        {
            foreach(var target in arena.Combatants)((MonoBehaviour)target).enabled=false;
            var hero=arena.Player;var weapon=hero.GetComponent<WeaponController>();var input=hero.GetComponent<MovementTestInput>();
            var barrel=Object.FindFirstObjectByType<ExplosiveBarrel>();
            hero.transform.position=barrel.transform.position+Vector3.up*1.5f;hero.GetComponent<Rigidbody2D>().position=hero.transform.position;
            weapon.State.SetSelected(!melee);
            var targetObject=GameObject.Find("NearZombie");targetObject.transform.position=hero.transform.position+Vector3.right*.9f;
            targetObject.GetComponent<Rigidbody2D>().position=targetObject.transform.position;targetObject.GetComponent<SandboxEnemy>().enabled=true;
            Physics2D.SyncTransforms();yield return null;yield return null;
            Assert.That(Vector2.Dot(weapon.AimDirection,Vector2.right),Is.GreaterThan(.95f),"First acquire real enemy to reproduce sticky aim");
            ClearArena();
            hero.transform.position=barrel.transform.position+Vector3.up;hero.GetComponent<Rigidbody2D>().position=hero.transform.position;Physics2D.SyncTransforms();
            input.Command=new PlayerCommand(Vector2.down);yield return null;yield return null;
            Assert.That(Vector2.Dot(weapon.AimDirection,Vector2.down),Is.GreaterThan(.99f),"Movement must replace aim at a dead enemy");
            input.Command=default;yield return null;
            Assert.That(Vector2.Dot(weapon.AimDirection,Vector2.down),Is.GreaterThan(.99f),"Keep facing barrel when stopping");
            input.Command=new PlayerCommand(Vector2.zero,attackHeld:true);yield return null;yield return null;
            input.Command=default;yield return new WaitForSeconds(.3f);
            Assert.That(barrel.ExplosionCount,Is.EqualTo(1),"Real weapon must hit barrel after turning away from last enemy");
            Assert.That(hero.ReadSnapshot().Health,Is.EqualTo(80));Assert.That(hero.ReadSnapshot().Armor,Is.Zero);
            Assert.That(hero.GetComponent<ActorMotor2D>().StunRemaining,Is.GreaterThan(1));Assert.That(arena.RemainingEnemies,Is.Zero);
        }
        private static void AssertContext()''')
print('Feedback code, plan and 3 real-input regression scenarios written')
