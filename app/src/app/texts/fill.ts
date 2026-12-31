// The machinery behind texts.ts: a text is a string with {name} placeholders, and its parameters are read out of it.
const PLACEHOLDER: RegExp = /\{(\w+)\}/g;

type PlaceholderNames<S extends string> = S extends `${string}{${infer Name}}${infer Rest}` ? Name | PlaceholderNames<Rest> : never;

/** No parameters for a text without placeholders, otherwise one object with a value per placeholder. */
export type TextParams<S extends string> = [PlaceholderNames<S>] extends [never]
  ? []
  : [params: Record<PlaceholderNames<S>, string | number>];

/** The text with every `{name}` replaced by `params.name`. */
export function fill<S extends string>(text: S, ...params: TextParams<S>): string {
  const values: Record<string, string | number> = params[0] ?? {};

  return text.replace(PLACEHOLDER, (placeholder: string, name: string) => String(values[name] ?? placeholder));
}

// A const type parameter keeps every text's literal type: that is what TextParams reads the placeholders from.
export function defineTexts<const T>(texts: T): T {
  return texts;
}
