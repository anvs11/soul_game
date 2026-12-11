from pathlib import Path
p=Path(__file__).resolve().parent.parent/'Game/Assets/_Game/Tests/PlayMode/Stage2RouteIntegrationTests.cs'
s=p.read_text(encoding='utf-8')
s=s.replace('foreach(var target in arena.Combatants)((MonoBehaviour)target).GetComponent<DamageReceiver>().ApplyDamage(new DamagePacket(-1,1000));', '''foreach(var target in arena.Combatants)
            {
                var component=(MonoBehaviour)target;
                component.enabled=true; // Died is published only by an enabled behaviour.
                component.GetComponent<DamageReceiver>().ApplyDamage(new DamagePacket(-1,1000));
            }''',1)
s=s.replace('var barrel=Object.FindFirstObjectByType<ExplosiveBarrel>();Assert.That(barrel,Is.Not.Null);', '''foreach(var target in arena.Combatants)
            {
                var component=(MonoBehaviour)target;
                component.transform.position=new Vector2(12,7);
                component.enabled=true;
            }
            var barrel=Object.FindFirstObjectByType<ExplosiveBarrel>();Assert.That(barrel,Is.Not.Null);''',1)
p.write_text(s,encoding='utf-8')
s=s.replace('body.position=(Vector2)barrel.transform.position+Vector2.left*1.2f;', 'arena.Player.transform.position=(Vector2)barrel.transform.position+Vector2.left*1.2f;body.position=arena.Player.transform.position;')
s=s.replace('arena.Player.GetComponent<Rigidbody2D>().position=new Vector2(-9,-1.8f);', 'arena.Player.transform.position=new Vector2(-9,-1.8f);arena.Player.GetComponent<Rigidbody2D>().position=arena.Player.transform.position;')
s=s.replace('arena.Player.GetComponent<Rigidbody2D>().position=new Vector2(14,7);', 'arena.Player.transform.position=new Vector2(14,7);arena.Player.GetComponent<Rigidbody2D>().position=arena.Player.transform.position;')
s=s.replace('hero.position=new Vector2(17,0);boss.GetComponent<Rigidbody2D>().position=new Vector2(13,0);', 'arena.Player.transform.position=new Vector2(17,0);hero.position=arena.Player.transform.position;boss.transform.position=new Vector2(13,0);boss.GetComponent<Rigidbody2D>().position=boss.transform.position;')
p.write_text(s,encoding='utf-8')
print('Isolated enemy damage subscriptions and barrel counter scenario')
