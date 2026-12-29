/*! 
 * Cities: Skylines II UI Module
 *
 * Id: DemandHeadroom
 * Author: CrNet0
 * Version: 0.1.0
 * Dependencies: 
 */
// Written by hand: small enough to need no bundler. React and the cs2 modules are globals of the game UI.

const NAMES = ["residentialLowDemand", "residentialMediumDemand", "residentialHighDemand", "commercialDemand", "industrialDemand", "officeDemand"];
const BARS = "game-ui/game/components/toolbar/top/city-info-field/demand-bars.tsx";
const SECTION = "game-ui/game/components/city-info-panel/city-info-demand/demand-section/demand-section.tsx";
const same = (a, b) => typeof a === "number" && typeof b === "number" && Math.abs(a - b) < 1e-4;

/**
 * Bars in the game's order whose value is the game's own get the wider scale.
 * Bars of other mods, or a list the game has reordered, stay as they are.
 */
export const remap = (items, native, levels) =>
  !Array.isArray(items) || levels?.length !== NAMES.length
    ? items
    : items.map((item, i) => (i < NAMES.length && same(item?.value, native[i]) ? { ...item, value: levels[i] } : item));

/** The demand page draws one section at a time and only tells its number, so the section is found by its value. */
export const rescale = (demand, native, levels, type) => {
  if (levels?.length !== NAMES.length) return demand;
  if (same(native[type], demand)) return levels[type];
  const matches = native.map((v, i) => i).filter((i) => same(native[i], demand));
  // Several bars at the same value are fine as long as they mean the same level.
  return matches.length > 0 && matches.every((i) => levels[i] === levels[matches[0]]) ? levels[matches[0]] : demand;
};

export default (registry) => {
  const React = window.React;
  const { bindValue, useValue } = window["cs2/api"];
  const native$ = NAMES.map((name) => window["cs2/bindings"].cityInfo[name + "$"]);
  const levels$ = bindValue("demandHeadroom", "levels", []);
  const useNative = () => native$.map((binding) => useValue(binding)); // always six, so the hook order is fixed

  const extend = (path, name, wrap) => {
    try {
      registry.extend(path, name, wrap);
    } catch (error) {
      console.warn(`[DemandHeadroom] ${name} not found in this game version, bars stay as the game draws them`, error);
    }
  };
  extend(BARS, "DemandBars", (Native) => (props) => {
    const native = useNative();
    const levels = useValue(levels$);
    return React.createElement(Native, { ...props, items: remap(props.items, native, levels) });
  });
  extend(SECTION, "DemandSection", (Native) => (props) => {
    const native = useNative();
    const levels = useValue(levels$);
    return React.createElement(Native, { ...props, demand: rescale(props.demand, native, levels, props.type) });
  });
};

export const hasCSS = false;
