/** What somebody has chosen in a list. The list goes on showing what is in force until the server agrees: it may refuse. */
export function chosenIn(event: Event, inForce: string): string {
  const list: HTMLSelectElement = event.target as HTMLSelectElement;
  const chosen: string = list.value;
  list.value = inForce;

  return chosen;
}
