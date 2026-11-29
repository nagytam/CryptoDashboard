Feature: Navigation
  Every page of the site can be reached from the main menu or opened directly.

  Scenario Outline: The main menu opens each page
    Given I open the dashboard
    When I click "<menu item>" in the main menu
    Then I see the page heading "<heading>"

    Examples:
      | menu item   | heading            |
      | Market cap  | Market capitalization |
      | Simulator   | Trade simulator    |
      | History     | Price history      |
      | Gemini Nano | Gemini Nano status |
      | Settings    | Settings           |
      | Disclaimer  | Disclaimer         |
      | Prices      | Crypto prices      |

  Scenario Outline: A page opens directly at its address
    Given I open the page "<route>"
    Then I see the page heading "<heading>"

    Examples:
      | route          | heading            |
      | market-cap     | Market capitalization |
      | simulator      | Trade simulator    |
      | history        | Price history      |
      | coin/BTCUSDT   | Bitcoin            |
      | gemini-nano    | Gemini Nano status |
      | settings       | Settings           |
      | disclaimer     | Disclaimer         |

  Scenario: An unknown address explains that the page was not found
    Given I open the page "no-such-page"
    Then I see the page heading "Page not found"
    When I click the link "Back to the prices"
    Then I see the page heading "Crypto prices"
