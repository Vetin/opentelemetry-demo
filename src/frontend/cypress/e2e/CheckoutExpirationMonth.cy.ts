// Copyright The OpenTelemetry Authors
// SPDX-License-Identifier: Apache-2.0

describe('Checkout expiration month', () => {
  beforeEach(() => {
    cy.intercept('GET', '/api/currency*', ['USD']);
    cy.intercept('GET', '/api/cart*', {
      userId: 'test-user',
      items: [
        {
          productId: 'test-product',
          quantity: 1,
          product: {
            id: 'test-product',
            name: 'Test Product',
            description: 'Test product description',
            picture: '',
            priceUsd: { currencyCode: 'USD', units: 1, nanos: 0 },
            categories: [],
          },
        },
      ],
    });
    cy.intercept('GET', '/api/shipping*', { currencyCode: 'USD', units: 0, nanos: 0 });
    cy.intercept('GET', '/api/recommendations*', []);
    cy.intercept('GET', '/api/data*', []);
    cy.visit('/cart');
  });

  it('offers December as month 12', () => {
    cy.get('#credit_card_expiration_month option[value="12"]').should('have.text', 'December');
    cy.get('#credit_card_expiration_month').select('December').should('have.value', '12');
  });
});

export {};
