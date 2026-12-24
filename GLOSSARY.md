# WhoOrderWhat Demo

A public demo of WhoOrderWhat, which turns a customer's direct message into an order that a small business can track and invoice.

## Language

**Conversation**:
The raw direct message text that a **Customer** sent to the business.
_Avoid_: Chat, prompt

**Extracted Order**:
The AI's reading of a **Conversation**: a suggested customer, items, dates and note. It is not an **Order** until a person reviews and saves it.
_Avoid_: Draft order, parsed order

**Order**:
A **Customer**'s confirmed request for one or more catalogue items. It is never deleted, only cancelled.
_Avoid_: Purchase, booking

**Customer**:
A person or organisation that places an **Order**.
_Avoid_: Client, buyer, user

**Product**:
A physical good the business sells, ordered by quantity. It is never deleted, only made inactive.
_Avoid_: Item, stock

**Solution**:
Work the business performs for a **Customer** at a date and time, such as a class. It has no quantity, is never deleted, only made inactive, and is shown to visitors as "Service".
_Avoid_: Service (except as on-screen wording), appointment

**Workspace**:
One visitor's private copy of the demo business: its customers, catalogue and orders. It belongs to an anonymous visitor and expires after 24 idle hours.
_Avoid_: User, account, tenant, session

**Unmatched Item**:
Something named in an **Extracted Order** that is not in the business's catalogue. It must be mapped to an existing entry or added as a new one before the **Order** is saved.
_Avoid_: Unknown product, blank line

**Invoice**:
A PDF request for payment for an **Order**.
_Avoid_: Bill, receipt
