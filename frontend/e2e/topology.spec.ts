import { test, expect } from '@playwright/test';

test.describe('GraphDev Architectural Visualizer E2E', () => {
  test.beforeEach(async ({ page }) => {
    // Intercept backend API calls with mock responses for stable, deterministic E2E tests
    await page.route('**/api/v1/topology', async route => {
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({
          nodes: [
            {
              serviceId: '11111111-1111-1111-1111-111111111111',
              name: 'OrderService',
              description: 'Order fulfillment microservice',
              ownerTeam: 'CheckoutSquad',
              languageOrFramework: '.NET 10',
              environment: 'Prod',
              createdAt: '2026-01-01T00:00:00Z',
              updatedAt: '2026-01-01T00:00:00Z',
              endpoints: [
                {
                  endpointId: 'ep-1',
                  serviceId: '11111111-1111-1111-1111-111111111111',
                  path: '/api/v1/orders',
                  httpMethod: 'POST',
                  schemaDefinition: '{"type":"object"}',
                  createdAt: '2026-01-01T00:00:00Z',
                  updatedAt: '2026-01-01T00:00:00Z'
                }
              ]
            },
            {
              serviceId: '22222222-2222-2222-2222-222222222222',
              name: 'PaymentGateway',
              description: 'Payment authorization service',
              ownerTeam: 'BillingSquad',
              languageOrFramework: 'Go',
              environment: 'Prod',
              createdAt: '2026-01-01T00:00:00Z',
              updatedAt: '2026-01-01T00:00:00Z',
              endpoints: []
            }
          ],
          edges: [
            {
              dependencyId: '33333333-3333-3333-3333-333333333333',
              sourceServiceId: '11111111-1111-1111-1111-111111111111',
              sourceServiceName: 'OrderService',
              targetServiceId: '22222222-2222-2222-2222-222222222222',
              targetServiceName: 'PaymentGateway',
              communicationType: 'REST',
              status: 'Active',
              createdAt: '2026-01-01T00:00:00Z',
              updatedAt: '2026-01-01T00:00:00Z'
            }
          ]
        })
      });
    });

    await page.route('**/api/v1/services/*/impact-analysis', async route => {
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({
          rootServiceId: '22222222-2222-2222-2222-222222222222',
          rootServiceName: 'PaymentGateway',
          totalImpactedServices: 1,
          impactedServices: [
            {
              serviceId: '11111111-1111-1111-1111-111111111111',
              name: 'OrderService',
              ownerTeam: 'CheckoutSquad',
              environment: 'Prod',
              depthFromSource: 1,
              viaCommunicationType: 'REST',
              dependencyId: '33333333-3333-3333-3333-333333333333'
            }
          ]
        })
      });
    });

    await page.goto('http://localhost:4200');
  });

  test('should display the header, stats, and canvas', async ({ page }) => {
    await expect(page.locator('.brand h1')).toHaveText('GraphDev');
    await expect(page.locator('.stat-pill .stat-num').first()).toHaveText('2');
    await expect(page.locator('.cy-canvas')).toBeVisible();
  });

  test('should open registration modal and allow creating a microservice', async ({ page }) => {
    await page.click('button:has-text("Register / Connect")');
    await expect(page.locator('.modal-dialog')).toBeVisible();

    await page.fill('input[placeholder="e.g. OrdersService"]', 'NotificationService');
    await page.fill('input[placeholder="e.g. CheckoutSquad"]', 'CommsSquad');

    // Submit form
    await page.click('button:has-text("Register Microservice")');
    await expect(page.locator('.alert-success')).toBeVisible();
  });
});
