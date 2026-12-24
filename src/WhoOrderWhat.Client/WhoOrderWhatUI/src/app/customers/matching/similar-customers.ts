import { CustomerModel } from '../models/customer.model';

const MAX_SUGGESTIONS = 3;

/**
 * Existing customers a name could be a misspelling or a first name of, closest first.
 * These are only suggestions: "Sara" and "Sarah" can be two people, so a person decides.
 */
export function findSimilarCustomers(name: string, customers: readonly CustomerModel[]): CustomerModel[] {
  const wanted = normalise(name);
  if (!wanted) {
    return [];
  }
  const isFirstNameOnly = !wanted.includes(' ');

  return customers
    .map((customer) => {
      const full = normalise(customer.name);
      // People often sign a DM with just their first name.
      const candidate = isFirstNameOnly ? full.split(' ')[0] : full;
      return { customer, distance: editDistance(wanted, candidate) };
    })
    .filter(({ distance }) => distance <= allowedTypos(wanted))
    .sort((a, b) => a.distance - b.distance)
    .slice(0, MAX_SUGGESTIONS)
    .map(({ customer }) => customer);
}

/** Short names differ by a letter all the time ("Tim", "Tom"), so they must match exactly. */
function allowedTypos(name: string): number {
  if (name.length < 4) {
    return 0;
  }
  return name.length < 10 ? 1 : 2;
}

function normalise(name: string): string {
  return name
    .normalize('NFD')
    .replace(/\p{Diacritic}/gu, '')
    .toLowerCase()
    .trim()
    .replace(/\s+/g, ' ');
}

/** Levenshtein distance: single-letter insertions, deletions and substitutions between two words. */
function editDistance(a: string, b: string): number {
  let previous = Array.from({ length: b.length + 1 }, (_, i) => i);
  for (let i = 1; i <= a.length; i++) {
    const current = [i];
    for (let j = 1; j <= b.length; j++) {
      const substitution = previous[j - 1] + (a[i - 1] === b[j - 1] ? 0 : 1);
      current[j] = Math.min(previous[j] + 1, current[j - 1] + 1, substitution);
    }
    previous = current;
  }
  return previous[b.length];
}
