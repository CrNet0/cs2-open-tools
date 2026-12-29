import test from "node:test";
import assert from "node:assert/strict";
import register, { remap, rescale } from "../../src/DemandHeadroom/UI/DemandHeadroom.mjs";

const native = [1, 0.4, 1, 0, 0.7, 1];
const levels = [0.9, 0.13, 0.5, 0, 0.23, 0.34];
const items = native.map((value, i) => ({ key: "k" + i, color: "c", value }));

test("the six native bars get the new values and keep the rest", () => {
  const out = remap(items, native, levels);
  assert.deepEqual(out.map((x) => x.value), levels);
  assert.deepEqual(out[0], { key: "k0", color: "c", value: 0.9 });
  assert.equal(items[0].value, 1, "input unchanged");
});
test("a seventh bar and a bar with a foreign value stay", () => {
  const seventh = { key: "Tourist", value: 0.6 };
  assert.equal(remap([...items, seventh], native, levels)[6], seventh);
  const odd = items.map((x, i) => (i === 1 ? { ...x, value: 0.9 } : x));
  assert.equal(remap(odd, native, levels)[1].value, 0.9);
});
test("before the first update, or with another shape, nothing changes", () => {
  assert.equal(remap(items, native, []), items);
  assert.equal(remap(undefined, native, levels), undefined);
  assert.equal(rescale(1, native, [], 0), 1);
});
test("a section is found by its number, then by its value", () => {
  assert.equal(rescale(1, native, levels, 2), 0.5);
  assert.equal(rescale(0.7, native, levels, undefined), 0.23);
  assert.equal(rescale(1, native, levels, undefined), 1, "ambiguous: leave it");
  assert.equal(rescale(0.55, native, levels, 9), 0.55, "another mod's section");
});
test("registers both components, and survives a game without them", () => {
  const seen = [];
  globalThis.window = {
    React: { createElement: (type, props) => ({ type, props }) },
    "cs2/api": {
      bindValue: (group, name, fallback) => ({ group, name, fallback }),
      useValue: (b) => (b.group === "demandHeadroom" ? levels : native[b.index]),
    },
    "cs2/bindings": {
      cityInfo: { residentialLowDemand$: { index: 0 }, residentialMediumDemand$: { index: 1 }, residentialHighDemand$: { index: 2 }, commercialDemand$: { index: 3 }, industrialDemand$: { index: 4 }, officeDemand$: { index: 5 } },
    },
  };
  register({ extend: (path, name, wrap) => seen.push([name, wrap]) });
  assert.deepEqual(seen.map((s) => s[0]), ["DemandBars", "DemandSection"]);
  assert.deepEqual(seen[0][1]("Bars")({ items }).props.items.map((x) => x.value), levels);
  assert.equal(seen[1][1]("Section")({ demand: 1, type: 5 }).props.demand, 0.34);
  const warn = console.warn;
  console.warn = () => {};
  register({ extend: () => { throw new Error("gone"); } });
  console.warn = warn;
});
