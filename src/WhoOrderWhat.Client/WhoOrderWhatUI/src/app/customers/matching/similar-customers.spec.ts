import { describe, expect, it } from 'vitest';
import { findSimilarCustomers } from './similar-customers';

const CUSTOMERS = ['Sarah Tan', 'John Miller', 'Maya Patel', 'Tom Baker', 'José Silva', 'Sarah Lim'].map(
  (name, index) => ({ id: String(index), name }),
);

const similarTo = (name: string) => findSimilarCustomers(name, CUSTOMERS).map((customer) => customer.name);

describe('findSimilarCustomers', () => {
  it.each([
    ['Sara Tan', ['Sarah Tan']],
    ['jhon miller', ['John Miller']],
    ['  JOSE  silva ', ['José Silva']],
  ])('finds the customer behind the misspelling "%s"', (name, expected) => {
    expect(similarTo(name)).toEqual(expected);
  });

  it('matches a first name on its own, offering everyone who shares it', () => {
    expect(similarTo('john')).toEqual(['John Miller']);
    expect(similarTo('sara')).toEqual(['Sarah Tan', 'Sarah Lim']);
  });

  it.each(['Priya', 'Tim', 'John Smith', 'Sarah Jones', ''])('suggests nobody for "%s"', (name) => {
    expect(similarTo(name)).toEqual([]);
  });
});
