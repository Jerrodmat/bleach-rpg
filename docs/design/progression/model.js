// Design sandbox only. The opening follows Journey, Training, Balance, CombatFlow
// and OpposedAttacks. The investment curve and contract roster are proposals.
const HuntModel = (() => {
  const paths = ["Human", "Soul Reaper", "Quincy", "Hollow", "Fullbringer", "Arrancar"];
  const realms = ["Karakura Town", "Seireitei", "Hueco Mundo"];
  const disciplines = ["Zanjutsu", "Hoho", "Hakuda", "Arts"];
  const presets = [
    // Focus order, then investment priorities. Each digit is a discipline index.
    ["Finisher", "003303", [0, 3, 2, 1]],
    ["Counter", "221121", [2, 1, 0, 3]],
    ["Caster", "331131", [3, 1, 2, 0]],
    ["Aerial", "110010", [1, 0, 3, 2]],
    ["Hybrid", "003322", [0, 3, 2, 1]]
  ];
  const power = level => 12 + 2 * (level - 1) + (level >= 3 ? 4 : 0);
  const health = level => 100 + 12 * (level - 1) + (level >= 3 ? 20 : 0);
  const focus = level => Math.min(6, level);
  const budget = level => Math.max(0, Math.floor(level / 2) - 3);
  const bonus = points => points + Math.min(10, points);
  const xp = level => 20 * level + 40;
  const contractXp = level => level === 100 ? 0 : xp(level) + xp(level + 1);
  const total = values => values.reduce((a, b) => a + b, 0);

  function build(level, preset) {
    const [, order, priorities] = presets[preset];
    const points = [0, 0, 0, 0], investment = [0, 0, 0, 0];
    for (const index of order.slice(0, focus(level))) points[index]++;
    for (let i = 0; i < budget(level); i++) {
      const slot = preset === 4 ? i % 4 : Math.floor(i / 20);
      investment[priorities[slot]]++;
    }
    return { points, investment };
  }

  // Fixed story targets use the existing direct hit, excluding specials.
  const story = [
    [0, "Bell Thief · trial", 1, 42, 9, 1.02, "Let the warning start, then block. A clean three-hit string ends the fight."],
    [0, "Bell Thief", 3, 72, 9, .81, "Use a fresh target to practice a ground finisher."],
    [0, "The Tollkeeper", 4, 245, 26, 1.22, "Move off your own echo before it returns."],
    [1, "Fallen Guard", 4, 90, 13, .81, "Launch or interrupt with a heavy hit."],
    [1, "Warden Shino", 5, 490, 30, 1.22, "Complete a ground string to free a sealed art."],
    [2, "Dune Stalker", 6, 135, 17, .81, "Break a windup with a finisher."],
    [2, "The Bone Choir", 7, 735, 34, 1.22, "Bait the three marks apart. Save your burst for the rest between phrases."]
  ].map(([realm, name, level, hp, hit, warning, cue]) =>
    ({ realm, name, level, hp, hit, warning, cue, role: "Story" }));

  // HP in reference chains, primary hit as % of reference life, seconds to impact.
  const roster = [
    [0, "Rail Skitter", "Scout", 1, 10, .85, "Rails spark along a fixed line. Sidestep the rush or meet it with a parry."],
    [0, "Chime Moth", "Support", 1.3, 9, 1.15, "A tether brightens an ally's shell. Hit the moth or pull the ally out of the circle."],
    [0, "Crossing Brute", "Elite", 4.5, 22, 1.25, "A raised barrier precedes a slam. Step behind it or punish the two-second recovery."],
    [0, "The Last Conductor", "Guardian", 14, 24, 1.35, "One track lights up, then a second. Bait the first charge into a signal to cancel the next."],
    [1, "Ink Sentry", "Ranged", 1.2, 12, 1, "A brush draws the shot's path. Cross it after aim locks or interrupt the stroke."],
    [1, "Gate Lancer", "Frontline", 2, 15, .95, "The spear lowers into a lane. Parry the thrust or circle past the tip."],
    [1, "Seal Magistrate", "Elite", 5, 20, 1.1, "A seal follows your last cast. Leave its border or finish a string to dispel it."],
    [1, "The Empty Standard", "Guardian", 16, 25, 1.3, "The banner copies a thrust one beat later. Cut the banner or dodge across both lines."],
    [2, "Salt Jackal", "Scout", 1.1, 11, .8, "The howling jackal commits first. Launch it or dodge toward its partner."],
    [2, "Dune Cantor", "Support", 1.5, 12, 1.2, "A rising note marks the next blast. Stagger the singer or leave the marked sand."],
    [2, "Glass Burrower", "Elite", 5.5, 23, 1.25, "Two ridges converge on a breach. Keep moving or jump, then strike the exposed flank."],
    [2, "The Salt Crown", "Guardian", 18, 26, 1.4, "Three spires conduct a wave. Break one to open a lane or jump the expanding ring."]
  ].map(([realm, name, role, chains, percent, warning, cue]) =>
    ({ realm, name, role, chains, percent, warning, cue }));

  function target(row, level) {
    if (row.role === "Story") return row;
    const reference = 4 * power(level) * (1.25 + Math.min(20, budget(level)) * .01);
    return { ...row, level, hp: Math.round(reference * row.chains),
      hit: Math.round(health(level) * row.percent / 100) };
  }

  function evaluate(level, path, rank, loadout, enemy) {
    const { points, investment } = loadout;
    const form = level < 3 ? 0 : path;
    const p = power(level);
    const tempo = [100, 117, 106, 100, 100, 111][form];
    const scale = (raw, i) => Math.round(raw * (100 + 6 * points[i] + 2 * rank + bonus(investment[i])) / 100);
    const chain = air => [85, 105, 175].map(strike => {
      const style = !air && form === 1 ? 125 : 100;
      const raw = Math.round(p * strike * style * (air ? 100 : tempo) / 1e6);
      return scale(raw, air ? 1 : 0);
    });
    const ground = chain(false);
    const hp = health(level) + 12 * points[2] + 4 * rank +
      Math.round(health(level) * bonus(investment[2]) / 200);
    let hits = 0, dealt = 0;
    while (dealt < enemy.hp) dealt += ground[hits++ % 3];
    return {
      hp, power: p, ground, chain: total(ground), air: total(chain(true)),
      counter: scale(Math.round(p * 3.2), 2), art: scale(p * (form === 2 ? 3 : 2), 3),
      ultimate: level >= 6 ? scale(p * 5, 3) : 0, dodge: 15 - 2 * points[1] - rank,
      hits, lethal: Math.ceil(hp / enemy.hit)
    };
  }
  // How much ground damage can this setup give up without adding another hit?
  function spareGroundPoints(level, path, rank, loadout, enemy) {
    const draft = { points: loadout.points, investment: [...loadout.investment] };
    const hits = evaluate(level, path, rank, draft, enemy).hits;
    let spare = 0;
    while (draft.investment[0] > 0) {
      draft.investment[0]--;
      if (evaluate(level, path, rank, draft, enemy).hits !== hits) break;
      spare++;
    }
    return spare;
  }
  return { paths, realms, disciplines, presets, power, health, focus, budget, bonus,
    xp, contractXp, total, build, story, roster, target, evaluate, spareGroundPoints };
})();

if (typeof module !== "undefined") module.exports = HuntModel;
