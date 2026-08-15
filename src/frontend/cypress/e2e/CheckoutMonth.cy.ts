// Copyright The OpenTelemetry Authors
// SPDX-License-Identifier: Apache-2.0

describe('Checkout month selector', () => {
  it('offers December as month 12', () => {
    cy.intercept('GET', '/api/currency*', ['USD']);
    cy.intercept('GET', '/api/cart*', {
      userId: 'checkout-month-test',
      items: [
        {
          productId: 'checkout-month-test-product',
          quantity: 1,
          product: {
            id: 'checkout-month-test-product',
            name: 'Test product',
            description: 'Test product',
            picture: '',
            priceUsd: { currencyCode: 'USD', units: 1, nanos: 0 },
            categories: [],
          },
        },
      ],
    });
    cy.intercept('GET', '/api/recommendations*', []);
    cy.intercept('GET', '/api/shipping*', { currencyCode: 'USD', units: 0, nanos: 0 });
    cy.intercept('POST', '/flagservice/**', '');

    cy.visit('/cart');

    cy.get('#credit_card_expiration_month').select('12').find(':selected').should('have.text', 'December');
  });
});

export {};
