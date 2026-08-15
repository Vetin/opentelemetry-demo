// Copyright The OpenTelemetry Authors
// SPDX-License-Identifier: Apache-2.0

import { getElementByField } from '../../utils/Cypress';
import { CypressFields } from '../../utils/enums/CypressFields';

describe('Checkout failure', () => {
  it('keeps checkout details and allows retry after an order failure', () => {
    const product = {
      id: 'test-product',
      name: 'Test Product',
      description: 'A product used to exercise checkout.',
      picture: '',
      priceUsd: { currencyCode: 'USD', units: 10, nanos: 0 },
      categories: ['test'],
    };
    const cart = {
      userId: 'test-user',
      items: [{ productId: product.id, quantity: 1, product }],
    };
    const shippingAddress = {
      streetAddress: '1600 Amphitheatre Parkway',
      city: 'Mountain View',
      state: 'CA',
      country: 'United States',
      zipCode: '94043',
    };
    let checkoutRequests = 0;

    cy.intercept('GET', '/api/cart*', cart);
    cy.intercept('GET', '/api/currency*', ['USD']);
    cy.intercept('GET', '/api/shipping*', { currencyCode: 'USD', units: 5, nanos: 0 });
    cy.intercept('GET', '/api/recommendations*', []);
    cy.intercept('GET', '/api/data*', []);
    cy.intercept('POST', '/api/checkout*', request => {
      checkoutRequests += 1;

      if (checkoutRequests === 1) {
        request.reply({
          delay: 500,
          statusCode: 500,
          body: { message: 'sensitive backend failure details' },
        });
        return;
      }

      request.reply({
        statusCode: 200,
        body: {
          orderId: 'test-order',
          shippingTrackingId: 'test-tracking',
          shippingCost: { currencyCode: 'USD', units: 5, nanos: 0 },
          shippingAddress,
          items: [
            {
              item: { productId: product.id, quantity: 1, product },
              cost: product.priceUsd,
            },
          ],
        },
      });
    }).as('checkoutAttempt');

    cy.visit('/cart');
    cy.contains('Test Product').should('be.visible');
    cy.get('#email').clear().type('retained@example.com');

    getElementByField(CypressFields.CheckoutPlaceOrder).click();
    getElementByField(CypressFields.CheckoutPlaceOrder)
      .should('be.disabled')
      .and('contain.text', 'Placing Order');
    getElementByField(CypressFields.CheckoutPlaceOrder).click({ force: true });

    cy.wait('@checkoutAttempt').its('response.statusCode').should('equal', 500);
    cy.wrap(null).then(() => expect(checkoutRequests).to.equal(1));
    cy.location('pathname').should('equal', '/cart');
    cy.contains('Test Product').should('be.visible');
    cy.get('#email').should('have.value', 'retained@example.com');
    cy.get('[role="alert"]')
      .should('contain.text', 'We couldn\u2019t place your order. Please try again.')
      .and('not.contain.text', 'sensitive backend failure details');
    getElementByField(CypressFields.CheckoutPlaceOrder)
      .should('be.enabled')
      .and('contain.text', 'Place Order')
      .click();

    cy.wait('@checkoutAttempt').its('response.statusCode').should('equal', 200);
    cy.wrap(null).then(() => expect(checkoutRequests).to.equal(2));
    cy.location('pathname').should('equal', '/cart/checkout/test-order');
  });
});

export {};
