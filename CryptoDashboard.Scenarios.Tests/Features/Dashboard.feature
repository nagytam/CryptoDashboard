Feature: Dashboard
  The home page shows the latest daily price of each coin, so a visitor can compare them at a glance.

  Scenario: The home page lists the latest prices of the coins
    Given I open the dashboard
    Then I see the page heading "Crypto prices"
    And I see the column header "Price"
    And I see the column header "1 day"
    And each coin on the dashboard has a chart link

  Scenario: The next buy and sell levels are explained as triggers, not orders
    Given I open the dashboard
    Then I see the column header "Next buy"
    And I see the column header "Next sell"
    And I see the text "These are triggers, not suggested orders"

  Scenario: A chart link opens the price history of the coin
    Given I open the dashboard
    When I open the chart of "Bitcoin"
    Then I see the page heading "Bitcoin"
    And I see the section "Daily history"
