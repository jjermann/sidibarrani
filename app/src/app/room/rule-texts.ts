import { computed, effect, linkedSignal, Signal } from '@angular/core';
import { RoomScreen, RuleSet } from '../api/types';
import { fill } from '../texts/fill';
import { TEXTS } from '../texts/texts';

export type RuleKey = keyof typeof TEXTS.rules.names;

const CHOICES: Partial<Record<string, Record<string, string>>> = TEXTS.rules.choices;
/** Where several changes stand in one sentence, the long names of the editor would be questions in the middle of it. */
const SHORT_NAMES: Partial<Record<string, string>> = TEXTS.rules.shortNames;
const TEN: number = 10;
/** More changes than this are counted: the bar at the bottom of a phone has no room for them. */
const MOST_NAMED: number = 2;

/** A value of a setting in words. A table that counts in tens also writes its target like that, so both numbers are named. */
export function valueText(key: RuleKey, value: RuleSet[RuleKey], rules: RuleSet): string {
  if (typeof value === 'boolean') {
    return value ? TEXTS.rules.on : TEXTS.rules.off;
  }

  return key === 'target' && rules.counting === 'Tens'
    ? fill(TEXTS.rules.inTens, { points: value, tens: Number(value) / TEN })
    : (CHOICES[key]?.[value] ?? String(value));
}

/**
 * What somebody else has changed about the rules since this person was ready for them, or saw them first; empty if nothing. Without a
 * word one would only see that one is no longer ready, or agree to rules one has not noticed.
 */
export function ruleNews(room: Signal<RoomScreen>): Signal<string> {
  const known: Signal<RuleSet> = linkedSignal<RoomScreen, RuleSet>({
    source: room,
    computation: ({ isReady, rules, rulesChangedBy }, previous) =>
      isReady || rulesChangedBy === null ? rules : (previous?.value ?? rules),
  });

  // Also while nobody reads the news: what was known before a change would otherwise be lost.
  effect(() => void known());

  return computed(() => {
    const { preset, rules, rulesChangedBy }: RoomScreen = room();
    const changes: string[] = changesOf(known(), rules);

    if (rulesChangedBy === null || changes.length === 0) {
      return '';
    }

    const text: string =
      preset !== 'Custom'
        ? TEXTS.rules.presets[preset]
        : changes.length > MOST_NAMED
          ? fill(TEXTS.setup.manyChanges, { count: changes.length })
          : changes.join(', ');

    return fill(TEXTS.setup.changedBy, { name: rulesChangedBy, changes: text });
  });
}

/** The settings that differ, each with its new value: `Zielpunkte: 500`. */
function changesOf(before: RuleSet, after: RuleSet): string[] {
  return (Object.keys(TEXTS.rules.names) as RuleKey[])
    .filter((key: RuleKey) => before[key] !== after[key])
    .map((key: RuleKey) =>
      fill(TEXTS.setup.change, { name: SHORT_NAMES[key] ?? TEXTS.rules.names[key], value: valueText(key, after[key], after) }),
    );
}
