// Run with node docs/design/progression/check.cjs. No packages required.
const assert = require("node:assert/strict");
const m = require("./model.js");
const untrained = { points: [0,0,0,0], investment: [0,0,0,0] };

// Mirrors the repository's BalanceTests for the prologue and all default paths.
assert.deepEqual(m.evaluate(1,1,0,untrained,m.story[0]).ground, [10,13,21]);
for (let path = 1; path <= 5; path++) {
  const result = m.evaluate(3,path,0,untrained,m.story[1]);
  assert.equal(result.chain, [0,107,77,73,73,81][path]);
  assert.equal(result.hits, 3);
  assert.equal(result.air, 73);
  assert.equal(result.counter, 64);
}
const xpTo = level => Array.from({length:level-1},(_,i)=>m.xp(i+1)).reduce((x,y)=>x+y,0);
const opening = 3*15 + 3*20 + 35 + 3*25 + 4*(20+32+44) + 60+92+124;
assert.equal(opening,875);
assert.equal(opening - xpTo(8),35);
assert.equal(xpTo(100),102960);
assert.equal(Math.ceil((xpTo(100)-opening)/(4*44+124)),341);
let earned = xpTo(8);
for (let tier=8;tier<100;tier+=2) {
  earned += m.contractXp(tier);
  assert.equal(earned,xpTo(tier+2));
}
assert.equal(m.contractXp(100),0);
assert.deepEqual([0,10,11,20].map(m.bonus),[0,20,21,30]);
for (let level=1;level<=100;level++) {
  for (let i=0;i<m.presets.length;i++) {
    const build = m.build(level,i);
    assert.equal(m.total(build.points),m.focus(level));
    assert.equal(m.total(build.investment),m.budget(level));
    assert.ok(build.points.every(n=>Number.isInteger(n)&&n>=0&&n<=3));
    assert.ok(build.investment.every(n=>Number.isInteger(n)&&n>=0&&n<=20));
  }
}
assert.equal(new Set(m.roster.map(r=>r.name)).size,12);
let samples = 0;
for (const row of m.roster) {
  let smallest = Infinity, largest = 0;
  for (let tier=8;tier<=100;tier+=2) {
    const enemy = m.target(row,tier);
    assert.ok(enemy.warning>=.8 && enemy.hit>0);
    if (tier>8) assert.ok(enemy.hp>m.target(row,tier-2).hp);
    for (let path=1;path<=5;path++) for (let rank=0;rank<=5;rank++) {
      for (let i=0;i<m.presets.length;i++) {
        const build = m.build(tier,i);
        const r = m.evaluate(tier,path,rank,build,enemy);
        const damage = n => Math.floor(n/3)*r.chain + m.total(r.ground.slice(0,n%3));
        assert.ok(damage(r.hits)>=enemy.hp && damage(r.hits-1)<enemy.hp);
        assert.ok((r.lethal-1)*enemy.hit<r.hp && r.lethal*enemy.hit>=r.hp);
        assert.ok(r.lethal>=4 && r.dodge>=4);
        smallest = Math.min(smallest,r.hits);
        largest = Math.max(largest,r.hits);
        samples++;
      }
    }
  }
  console.log(row.name,smallest+"–"+largest,"ground hits");
}
const magistrate = m.target(m.roster.find(r=>r.name==="Seal Magistrate"),40);
assert.equal(magistrate.hp,2670);
assert.equal(magistrate.hit,118);
for (const [preset,hits,lethal] of [[0,11,6],[1,15,7],[4,13,6]]) {
  const result = m.evaluate(40,1,5,m.build(40,preset),magistrate);
  assert.deepEqual([result.hits,result.lethal],[hits,lethal]);
}
const finisher = m.build(40,0);
assert.equal(m.spareGroundPoints(40,1,5,finisher,magistrate),3);
assert.deepEqual(finisher.investment,[17,0,0,0]);
finisher.investment = [14,0,3,0];
const tuned = m.evaluate(40,1,5,finisher,magistrate);
assert.deepEqual([tuned.hits,tuned.hp,tuned.counter],[11,626,349]);
assert.equal(m.spareGroundPoints(40,1,5,finisher,magistrate),0);
console.log(samples,"on-level contract comparisons passed.");
