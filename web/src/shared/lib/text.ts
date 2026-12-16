/** Avatar initials as in the prototype: first letters of the first and last word, Arabic "ال" dropped. */
export function initials(fullName: string): string {
  const words = fullName.trim().split(/\s+/).map((word) => word.replace(/^ال(?=..)/, ''));
  const first = words[0]?.[0] ?? '';
  const last = words.length > 1 ? (words[words.length - 1]?.[0] ?? '') : '';
  return (first + last).toUpperCase();
}
